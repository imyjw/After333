using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.OwnedCards;
using Project333.Runtime.Presentation.Settings;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    // Preview scenes preserve every open scene, including unsaved user edits. No login or request method runs.
    public sealed class OwnedCardsPresentationTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private Scene _scene;
        private OwnedCardsSceneController _controller;
        private long _originalGold;

        [SetUp]
        public void OpenIsolatedSceneCopy()
        {
            _originalGold = AccountSessionState.ResourceGold;
            SetGold(100000);
            _scene = EditorSceneManager.OpenPreviewScene("Assets/OwnedCards_VSlice.unity");
            _controller = _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<OwnedCardsSceneController>(true)).Single();
            _controller.enabled = false;
            _controller.MaterializeOwnedCardsUiForEditor();
            Present(new OwnedCardDto { CardId = "Cerberus", CopyCount = 100, UpgradeLevel = 1 });
        }

        [TearDown]
        public void CloseOnlyThePreviewScene()
        {
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            SetGold(_originalGold);
        }

        [Test]
        public void InitialCollection_IsTwelveCardsWideAndDoesNotOpenDetail()
        {
            Assert.That(_controller.IsCardDetailOpen, Is.False);
            Assert.That(Field<RectTransform>("_detailPanelRoot").gameObject.activeInHierarchy, Is.False);
            var grid = Field<RectTransform>("_cardGridRoot");
            // 5x2 pages (user 2026-12-02); the scene's former slots 10-11 stay hidden.
            Assert.That(grid.Cast<Transform>().Count(slot => slot.gameObject.activeSelf), Is.EqualTo(10));
            Assert.That(grid.GetComponent<GridLayoutGroup>().constraintCount, Is.EqualTo(5));
            var panel = (RectTransform)grid.parent;
            Assert.That(panel.GetComponent<CanvasGroup>(), Is.Not.Null, "Modal must have a gallery interaction group.");
            Assert.That(panel.anchorMax.x, Is.LessThan(.76f), "The right side holds the current run deck panel.");
            Assert.That(grid.GetComponentsInChildren<Button>().Count(button => button.interactable), Is.EqualTo(10));
        }

        [Test]
        public void ActualGridClick_OpensCardAndCloseReopensTheSamePage()
        {
            _controller.ShowNextPageFromUi();
            var page = Field<int>("_currentPageIndex");
            Field<RectTransform>("_cardGridRoot").GetChild(0).GetComponent<Button>().onClick.Invoke();
            Assert.That(_controller.IsCardDetailOpen, Is.True);
            var selected = Field<string>("_selectedCardId");
            Assert.That(Field<Text>("_detailTitleText").text, Is.Not.Empty);
            // Units/buildings show their Idle visual; spells show the artwork (landscape window, 2026-12-02).
            var idle = Field<Image>("_detailIdleImage");
            var artwork = Field<Image>("_detailArtworkImage");
            Assert.That(idle.gameObject.activeSelf ? idle.sprite : artwork.sprite, Is.Not.Null);
            _controller.CloseCardDetailFromUi();
            Assert.That(_controller.IsCardDetailOpen, Is.False);
            Assert.That(Field<int>("_currentPageIndex"), Is.EqualTo(page));
            Field<RectTransform>("_cardGridRoot").GetChild(0).GetComponent<Button>().onClick.Invoke();
            Assert.That(_controller.IsCardDetailOpen, Is.True);
            Assert.That(Field<string>("_selectedCardId"), Is.EqualTo(selected));
        }

        [Test]
        public void CloseDuringUpgrade_DoesNotCancelRequestAndResponseStaysHidden()
        {
            _controller.SelectCardFromGrid("Cerberus");
            var cancellation = new CancellationTokenSource();
            Set("_upgradeCancellation", cancellation);
            Set("_isUpgradingCard", true);
            _controller.CloseCardDetailFromUi();
            Assert.That(cancellation.IsCancellationRequested, Is.False);
            Assert.That(Field<CancellationTokenSource>("_upgradeCancellation"), Is.SameAs(cancellation));
            Assert.That(Field<bool>("_isUpgradingCard"), Is.True);
            Invoke("ApplyUpgradeResponseToOwnedCards", new UpgradeCardResponse
            {
                UpgradedCard = new OwnedCardDto { CardId = "Cerberus", CopyCount = 95, UpgradeLevel = 2 }
            });
            Assert.That(_controller.IsCardDetailOpen, Is.False, "Server completion must not unexpectedly reopen a dismissed modal.");
            _controller.SelectCardFromGrid("Cerberus");
            Assert.That(Field<Text>("_detailLevelText").text, Is.EqualTo("Lv.2"));
            Assert.That(Field<Text>("_detailOwnershipText").text, Does.Contain("95"));
        }

        [Test]
        public void PageBounds_KeepTwelveSlotsAndDisableOnlyUnusedLastPageCards()
        {
            var count = ((ICollection)typeof(OwnedCardsSceneController).GetField("_cardGridEntries", Hidden).GetValue(_controller)).Count;
            var pages = Math.Max(1, (count + 9) / 10);
            for (var i = 0; i < pages + 3; i++) _controller.ShowNextPageFromUi();
            Assert.That(Field<int>("_currentPageIndex"), Is.EqualTo(pages - 1));
            Assert.That(Field<Button>("_nextPageButton").interactable, Is.False);
            var expected = count - (pages - 1) * 10;
            var grid = Field<RectTransform>("_cardGridRoot");
            Assert.That(grid.Cast<Transform>().Count(slot => slot.gameObject.activeSelf), Is.EqualTo(10));
            Assert.That(grid.GetComponentsInChildren<Button>().Count(button => button.interactable), Is.EqualTo(expected));
            Assert.That(_controller.IsCardDetailOpen, Is.False);
            for (var i = 0; i < pages + 3; i++) _controller.ShowPreviousPageFromUi();
            Assert.That(Field<int>("_currentPageIndex"), Is.Zero);
            Assert.That(Field<Button>("_previousPageButton").interactable, Is.False);
        }

        [Test]
        public void MaterializeTwice_PreservesSerializedCardControlsAndOneModal()
        {
            var detail = Field<RectTransform>("_detailPanelRoot");
            var upgrade = Field<Button>("_upgradeButton");
            var artwork = Field<Image>("_detailArtworkImage");
            _controller.MaterializeOwnedCardsUiForEditor();
            _controller.MaterializeOwnedCardsUiForEditor();
            Assert.That(Field<RectTransform>("_detailPanelRoot"), Is.SameAs(detail));
            Assert.That(Field<Button>("_upgradeButton"), Is.SameAs(upgrade));
            Assert.That(Field<Image>("_detailArtworkImage"), Is.SameAs(artwork));
            Assert.That(_controller.GetComponentsInChildren<RectTransform>(true).Count(rect => rect.name == "CardDetailModal"), Is.EqualTo(1));
        }

        [Test]
        public void CollectionRefresh_DoesNotJumpTheOpenDetailBackToTop()
        {
            _controller.SelectCardFromGrid("Cerberus");
            var scroll = Field<ScrollRect>("_detailScroll");
            scroll.content.anchoredPosition = new Vector2(0f, 100f);
            Present(new OwnedCardDto { CardId = "Cerberus", CopyCount = 99, UpgradeLevel = 1 });
            Assert.That(_controller.IsCardDetailOpen, Is.True);
            Assert.That(scroll.content.anchoredPosition.y, Is.EqualTo(100f).Within(.01f), "A server collection refresh must preserve the current reading position.");
        }
        [Test]
        public void BuyModal_KeepsQuantityOnLocalizationAndConsumesFirstBack()
        {
            var menu = _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<GlobalSettingsMenuController>(true)).Single();
            typeof(GlobalSettingsMenuController).GetField("_sceneName", Hidden).SetValue(menu, "OwnedCards_VSlice");
            _controller.SelectCardFromGrid("Cerberus");
            Present(new OwnedCardDto { CardId = "Cerberus", CopyCount = 4, UpgradeLevel = 1 });
            _controller.OpenCopyPurchaseFromUi();
            _controller.SetCopyPurchaseQuantityToNextFromUi();
            Assert.That(_controller.CopyPurchaseQuantity, Is.EqualTo(6));
            Assert.That(_controller.SelectedCardQuote.TotalGold, Is.EqualTo(180));
            Assert.That(_controller.SelectedCardQuote.BalanceAfter, Is.EqualTo(99820));
            _controller.ShowNextCardDetailFromUi();
            _controller.ShowPreviousCardDetailFromUi();
            _controller.SelectCardFromGrid("Kraken");
            Invoke("HandleLanguageChanged", Project333.Runtime.Presentation.Localization.After333Localization.CurrentLanguage);
            Assert.That(Field<string>("_selectedCardId"), Is.EqualTo("Cerberus"));
            Assert.That(_controller.IsCopyPurchasePopupOpen, Is.True);
            Assert.That(_controller.CopyPurchaseQuantity, Is.EqualTo(6));
            Assert.That(Field<Button>("_detailNextCardButton").gameObject.activeSelf, Is.False);
            typeof(GlobalSettingsMenuController).GetMethod("HandleSceneBackNavigation", Hidden).Invoke(menu, null);
            Assert.That(_controller.IsCopyPurchasePopupOpen, Is.False);
            Assert.That(_controller.IsCardDetailOpen, Is.True);
            typeof(GlobalSettingsMenuController).GetMethod("HandleSceneBackNavigation", Hidden).Invoke(menu, null);
            Assert.That(_controller.IsCardDetailOpen, Is.False);
        }

        [Test]
        public void NoAffordableCopies_DisablesPlusMaxAndConfirm()
        {
            SetGold(2);
            Present(new OwnedCardDto { CardId = "Cerberus", UpgradeLevel = 1, CopyCount = 13 });
            _controller.SelectCardFromGrid("Cerberus");
            _controller.OpenCopyPurchaseFromUi();
            _controller.SetCopyPurchaseQuantityToMaxFromUi();
            _controller.ChangeCopyPurchaseQuantityFromUi(20);
            var quote = _controller.SelectedCardQuote;
            Assert.That(quote.NeededForMax, Is.EqualTo(27));
            Assert.That(quote.NeededForNext, Is.Zero);
            Assert.That(quote.Affordable, Is.Zero);
            Assert.That(quote.GoldShortfall, Is.EqualTo(98));
            Assert.That(quote.Quantity, Is.EqualTo(1));
            Assert.That(Field<Button>("_maxCopies").interactable, Is.False);
            Assert.That(Field<Button>("_plusCopies").interactable, Is.False);
            Assert.That(Field<Button>("_copyPurchaseConfirmButton").interactable, Is.False);
        }

        [Test]
        public void FilteredUpgrade_PreservesJustUpgradedDetailEvenWithNoMatches()
        {
            var filter = Field<OwnedCardCollectionFilter>("_collectionFilter");
            filter.UpgradeReadyOnly = true;
            _controller.SelectCardFromGrid("Cerberus");
            Invoke("ApplyUpgradeResponseToOwnedCards", new UpgradeCardResponse
            {
                UpgradedCard = new OwnedCardDto { CardId = "Cerberus", UpgradeLevel = 2, CopyCount = 3 }
            });
            Assert.That(Field<IList>("_cardGridEntries").Count, Is.Zero);
            Assert.That(Field<string>("_selectedCardId"), Is.EqualTo("Cerberus"));
            Assert.That(Field<Text>("_detailLevelText").text, Is.EqualTo("Lv.2"));
            Assert.That(_controller.IsCardDetailOpen, Is.True);
        }

        [Test]
        public void Refresh_BlocksSelectingStaleCardsUntilItFinishes()
        {
            var refreshing = typeof(OwnedCardsSceneController).GetField("_isRefreshing", Hidden);
            refreshing.SetValue(_controller, true);
            _controller.SelectCardFromGrid("Cerberus");
            Assert.That(_controller.IsCardDetailOpen, Is.False);
            refreshing.SetValue(_controller, false);
            _controller.SelectCardFromGrid("Cerberus");
            Assert.That(_controller.IsCardDetailOpen, Is.True);
        }

        [Test]
        public void LoadFailure_OffersRetryAndReturnOutsideTheHiddenLegacyList()
        {
            Invoke("SetLoadFailure", true);
            Assert.That(Field<Button>("_retryButton").gameObject.activeInHierarchy, Is.True);
            Assert.That(Field<Text>("_returnLabel").gameObject.activeInHierarchy, Is.True);
            Assert.That(Field<Text>("_failureMessage").text, Is.Not.Empty);
            Invoke("SetLoadFailure", false);
            Assert.That(Field<Button>("_retryButton").gameObject.activeInHierarchy, Is.False);
        }

        [Test]
        public void Disable_CancelsEveryRequestAndClosesBothModals()
        {
            _controller.SelectCardFromGrid("Cerberus");
            var sources = new[] { new CancellationTokenSource(), new CancellationTokenSource(), new CancellationTokenSource() };
            Set("_refreshCancellation", sources[0]);
            Set("_upgradeCancellation", sources[1]);
            Set("_copyPurchaseCancellation", sources[2]);
            Set("_isPurchasingCopies", true);
            typeof(OwnedCardsSceneController).GetMethod("OnDisable", Hidden).Invoke(_controller, null);
            Assert.That(sources.All(source => source.IsCancellationRequested), Is.True);
            Assert.That(Field<bool>("_isPurchasingCopies"), Is.False);
            Assert.That(_controller.IsCardDetailOpen, Is.False);
        }

        [Test]
        public void CopyReceipt_MustMatchRequestedCardQuantityAndPrice()
        {
            var method = typeof(ServerCardCollectionClient).GetMethod("ValidateCopyReceipt", BindingFlags.Static | BindingFlags.NonPublic);
            var response = JsonUtility.FromJson<PurchaseCardCopiesResponse>(
                "{\"card\":{\"cardId\":\"Kraken\"},\"quantity\":2,\"account\":{\"id\":\"owner\"},\"wallet\":{\"resourceGold\":50},\"unitGoldCost\":20,\"resourceGoldCost\":40}");
            void Check(string id, int n, long unit) => method.Invoke(null, new object[] { response, id, n, unit });
            Assert.That(response.ResolvedWallet.ResolvedResourceGold, Is.EqualTo(50));
            Assert.DoesNotThrow(() => Check("Kraken", 2, 20));
            Assert.Throws<TargetInvocationException>(() => Check("Goblin", 2, 20));
            Assert.Throws<TargetInvocationException>(() => Check("Kraken", 1, 20));
            Assert.Throws<TargetInvocationException>(() => Check("Kraken", 2, 10));
            response.resourceGoldCost = 39;
            Assert.Throws<TargetInvocationException>(() => Check("Kraken", 2, 20));
        }

        [Test]
        public void SceneBackHandler_ClosesDetailWithoutBeginningSceneNavigation()
        {
            var menu = _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<GlobalSettingsMenuController>(true)).Single();
            typeof(GlobalSettingsMenuController).GetField("_sceneName", Hidden).SetValue(menu, "OwnedCards_VSlice");
            _controller.SelectCardFromGrid("Cerberus");
            Assert.That(_controller.IsCardDetailOpen, Is.True);
            typeof(GlobalSettingsMenuController).GetMethod("HandleSceneBackNavigation", Hidden).Invoke(menu, null);
            Assert.That(_controller.IsCardDetailOpen, Is.False);
            Assert.That((bool)typeof(GlobalSettingsMenuController).GetField("_isHandlingSceneBackNavigation", Hidden).GetValue(menu), Is.False);
            Assert.That(_scene.IsValid() && _scene.isLoaded, Is.True);
        }
        [TestCase("Cerberus", 0, 0)]
        [TestCase("Cerberus", 1000, 3)]
        [TestCase("Microreactor", 100, 0)]
        public void DetailUpgradeButton_RetainsUnavailableStates(string cardId, int copies, int level)
        {
            Present(new OwnedCardDto { CardId = cardId, CopyCount = copies, UpgradeLevel = level });
            _controller.SelectCardFromGrid(cardId);
            Assert.That(_controller.IsCardDetailOpen, Is.True);
            Assert.That(Field<Button>("_upgradeButton").interactable, Is.False);
            Assert.That(Field<Text>("_upgradeButtonLabel").text, Is.Not.Empty);
        }

        [TestCase("Golem", "물리 방어력", "3")]
        [TestCase("Golem", "마법 방어력", "0")]
        [TestCase("BlueDragon", "비용", "마나 9")]
        [TestCase("RedDragon", "비용", "마나 10")]
        [TestCase("Gwangma", "공격력", "30")]
        [TestCase("Gwangma", "체력", "60")]
        [TestCase("Werewolf", "공격력", "10")]
        [TestCase("Werewolf", "체력", "30")]
        public void CurrentDetail_UsesBattleDatabase(string cardId, string label, string expected)
        {
            Assert.That(CellValue(Model(cardId, 0), label), Is.EqualTo(expected));
        }

        [TestCase("ElfLongbowScout", "엘프")]
        [TestCase("A-111", "기계")]
        [TestCase("A-212", "기계")]
        [TestCase("A-301", "기계")]
        [TestCase("SkyBattleship", "기계")]
        [TestCase("StealthBomber", "기계")]
        [TestCase("A-413", "기계")]
        [TestCase("Tank", "기계")]
        [TestCase("ArmoredVehicle", "기계")]
        [TestCase("AntiAircraftGun", "기계")]
        [TestCase("A-112", "기계")]
        public void CurrentDetail_ShowsUnitRaceAfterAffiliation(string cardId, string race)
        {
            Assert.That(Model(cardId, 0).AffiliationLine, Does.EndWith(" · " + race));
        }

        [Test]
        public void CurrentDetail_IgnoresStaleAssetStatsAndCost()
        {
            var original = Asset("Golem");
            var stale = UnityEngine.Object.Instantiate(original);
            try
            {
                var serialized = new UnityEditor.SerializedObject(stale);
                serialized.FindProperty("_physicalDefense").intValue = 99;
                serialized.FindProperty("_attack").intValue = 999;
                serialized.FindProperty("_cost").FindPropertyRelative("_mana").intValue = 99;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var model = Model(stale, 0);
                Assert.That(CellValue(model, "물리 방어력"), Is.EqualTo("3"));
                Assert.That(CellValue(model, "비용"), Is.EqualTo("마나 2"));
                Assert.That(model.StatCells.Any(cell => cell.Value.Contains("999")), Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(stale); }
        }

        [TestCase("firebolt")]
        [TestCase("RPG")]
        [TestCase("Firewall")]
        [TestCase("FireSpear")]
        [TestCase("WhitePhosphorusGrenade")]
        [TestCase("TimedBomb")]
        [TestCase("BiochemicalBomb")]
        [TestCase("ReboundingQi")]
        public void CurrentDetail_ShowsUpgradedSpellDamage(string cardId)
        {
            var record = JsonCardDefinitionDatabase.FromJson(Resources.Load<TextAsset>("Project333/Data/cards").text).Cards.Single(c => c.Id == cardId);
            var model = Model(cardId, 3);
            var expectedDamage = (record.Damage + 6).ToString();
            var damage = model.StatCells.Single(cell => cell.Label.StartsWith("피해량", StringComparison.Ordinal));
            Assert.That(damage.Value, Is.EqualTo(expectedDamage), "User 2026-12-11: +1/+2/+3 damage, summed; Lv.3 total +6.");
            Assert.That(model.EffectText, Does.Contain(expectedDamage).And.Not.Contain("효과 (기본 수치)"),
                "User 2026-12-28: spell effect text reflects the upgraded damage directly without '(기본 수치)'.");
            Assert.That(model.AffiliationLine, Does.Not.Contain("·"));
        }

        [Test]
        public void NuclearDetail_UsesCurrentJsonAndLeveledImmediateDamageWithoutCreatingAnAssetFile()
        {
            var asset = ScriptableObject.CreateInstance<ScriptedSpellCardDefinitionAsset>();
            try
            {
                asset.ConfigureBaseForTests("Nuclear", "뉴클리어", new ResourceSetData(0, 0, 1, 0));
                asset.ConfigureForTests("nuclear", damage: 999, damageType: Project333.Runtime.Domain.Cards.DamageType.Magic);
                foreach (var level in new[] { 0, 1, 3 })
                {
                    var model = Model(asset, level);
                    Assert.That(CellValue(model, "피해량 (고정)"), Is.EqualTo((100 + level * (level + 1) / 2).ToString()));
                    Assert.That(model.EffectText, Does.Contain("고정 데미지 " + (100 + level * (level + 1) / 2) + "을 입힌다."));
                    Assert.That(model.EffectText, Does.Contain("사용 당시 상대 전장에 있는 유닛(마스터 포함)에 영구 낙진 +1중첩.").And.Contain("중첩당 고정 피해 10."));
                    Assert.That(CellValue(model, "비용"), Is.EqualTo("전력 15")); // cards.json cost (2026-12-02: 13 → 15)
                    Assert.That(model.EffectText, Does.Not.Contain("999").And.Not.Contain("효과 (기본 수치)"));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(asset); }
        }

        [Test]
        public void EarthquakeDetail_UsesCurrentJsonAndUpgradedDamage_WithoutInventingUnitRace()
        {
            var asset = ScriptableObject.CreateInstance<ScriptedSpellCardDefinitionAsset>();
            try
            {
                asset.ConfigureBaseForTests("Earthquake", "지진", new ResourceSetData(0, 0, 10, 0));
                asset.ConfigureForTests("earthquake", damage: 999, damageType: Project333.Runtime.Domain.Cards.DamageType.Magic);
                foreach (var level in new[] { 0, 1, 3 })
                {
                    var model = Model(asset, level);
                    Assert.That(CellValue(model, "피해량 (물리)"), Is.EqualTo((10 + level * (level + 1) / 2).ToString()));
                    Assert.That(model.EffectText, Does.Contain("물리 데미지 " + (10 + level * (level + 1) / 2) + "을 입힌다.").And.Contain("건물에는 3배"));
                    Assert.That(CellValue(model, "비용"), Is.EqualTo("골드 3"));
                    Assert.That(model.RarityLabel, Is.EqualTo("Uncommon"));
                    Assert.That(model.AffiliationLine, Is.EqualTo("중립"));
                    Assert.That(model.EffectText, Does.Not.Contain("999").And.Not.Contain("효과 (기본 수치)"));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(asset); }
        }

        [Test]
        public void MeteorDetail_UsesCurrentJsonAndEveryUpgradeLevelWithoutUnitRace()
        {
            var asset = ScriptableObject.CreateInstance<ScriptedSpellCardDefinitionAsset>();
            try
            {
                asset.ConfigureBaseForTests("Meteor", "메테오", new ResourceSetData(0, 0, 10, 0));
                asset.ConfigureForTests("meteor", damage: 999, damageType: Project333.Runtime.Domain.Cards.DamageType.Physical);
                for (var level = 0; level <= CardUpgradeRules.MaxLevel; level++)
                {
                    var model = Model(asset, level);
                    Assert.That(CellValue(model, "피해량 (마법)"), Is.EqualTo((40 + level * (level + 1) / 2).ToString()));
                    Assert.That(model.EffectText, Does.Contain("마법 데미지 " + (40 + level * (level + 1) / 2) + "을 입힌다."));
                    Assert.That(CellValue(model, "비용"), Is.EqualTo("마나 7"));
                    Assert.That(model.RarityLabel, Is.EqualTo("Unique"));
                    Assert.That(model.AffiliationLine, Is.EqualTo("판타지"));
                    Assert.That(model.EffectText, Does.Not.Contain("999").And.Not.Contain("효과 (기본 수치)"));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(asset); }
        }

        [Test]
        public void CurrentDetail_AllCatalogCardsMatchBattleStatsAtEveryLevel()
        {
            var records = JsonCardDefinitionDatabase.FromJson(Resources.Load<TextAsset>("Project333/Data/cards").text).Cards;
            var catalog = Field<CardDefinitionCatalogAsset>("_cardCatalogAsset");
            var checkedCards = 0;
            foreach (var asset in catalog.Cards.Where(c => c != null))
            {
                var record = records.SingleOrDefault(c => c.Id == asset.CardId);
                if (record == null) continue;
                checkedCards++;
                for (var level = 0; level <= CardUpgradeRules.MaxLevel; level++)
                {
                    var model = Model(asset, level);
                    Assert.That(model.EffectText, Does.Not.Contain("변환 실패"), asset.CardId);
                    Assert.That(model.StatCells, Is.Not.Empty, asset.CardId);
                    var isOccupant = record.DefinitionType == JsonCardDefinitionKind.Unit || record.DefinitionType == JsonCardDefinitionKind.Building;
                    if (isOccupant && Project333.Runtime.Application.Services.CardStatDisplay.TryCreate(record.ToDefinition(), level, out var expected))
                    {
                        if (record.DefinitionType == JsonCardDefinitionKind.Unit)
                            Assert.That(CellValue(model, "공격력"), Is.EqualTo(expected.Attack.ToString()), asset.CardId + " attack");
                        Assert.That(CellValue(model, "체력"), Is.EqualTo(expected.Hp.ToString()), asset.CardId + " HP");
                        Assert.That(CellValue(model, "물리 방어력"), Is.EqualTo(record.PhysicalDefense.ToString()), asset.CardId);
                        Assert.That(CellValue(model, "마법 방어력"), Is.EqualTo(record.MagicDefense.ToString()), asset.CardId);
                    }
                    if (record.DefinitionType != JsonCardDefinitionKind.Unit)
                        Assert.That(model.AffiliationLine, Does.Not.Contain("·"), asset.CardId + ": only units show a race.");
                }
            }
            Assert.That(checkedCards, Is.GreaterThanOrEqualTo(36));
        }

        [Test]
        public void UpgradeCostsAndButtonAvailabilityUseNewScheduleAtEveryTargetLevel()
        {
            // Target Lv.1/2/3 costs (user 2026-12-13, CC-20261213-02): copies 3/10/30, gold 10/100/333, Stardust 1/5/20.
            var costs = new[] { (Copies: 3, Gold: 10L, Stardust: 1L), (Copies: 10, Gold: 100L, Stardust: 5L), (Copies: 30, Gold: 333L, Stardust: 20L) };
            var originalStardust = AccountSessionState.Stardust;
            try
            {
                for (var level = 0; level < costs.Length; level++)
                {
                    var cost = costs[level];
                    SetGold(cost.Gold); DetailWindowTestAccess.SetStardust(cost.Stardust);
                    Present(new OwnedCardDto { CardId = "Cerberus", CopyCount = cost.Copies, UpgradeLevel = level });
                    _controller.SelectCardFromGrid("Cerberus");
                    Assert.That(Field<Text>("_detailLevelText").text, Is.EqualTo("Lv." + level));
                    Assert.That(Field<Text>("_detailOwnershipText").text, Is.EqualTo($"보유 카드 {cost.Copies} / {cost.Copies}"));
                    Assert.That(Field<Text>("_upgradeButtonLabel").text, Is.EqualTo("Level Up"));
                    Assert.That(Field<Text>("_upgradeGoldText").text, Is.EqualTo(cost.Gold.ToString()));
                    Assert.That(Field<Button>("_upgradeButton").interactable, Is.True, "Exact materials at Lv." + (level + 1));
                    SetGold(cost.Gold - 1);
                    Present(new OwnedCardDto { CardId = "Cerberus", CopyCount = cost.Copies, UpgradeLevel = level });
                    Assert.That(Field<Button>("_upgradeButton").interactable, Is.False, "One gold short at Lv." + (level + 1));
                    SetGold(cost.Gold); DetailWindowTestAccess.SetStardust(cost.Stardust - 1);
                    Present(new OwnedCardDto { CardId = "Cerberus", CopyCount = cost.Copies, UpgradeLevel = level });
                    Assert.That(Field<Button>("_upgradeButton").interactable, Is.False, "One Stardust short at Lv." + (level + 1));
                    DetailWindowTestAccess.SetStardust(cost.Stardust);
                    Present(new OwnedCardDto { CardId = "Cerberus", CopyCount = cost.Copies - 1, UpgradeLevel = level });
                    Assert.That(Field<Button>("_upgradeButton").interactable, Is.False, "One card short at Lv." + (level + 1));
                }
            }
            finally { DetailWindowTestAccess.SetStardust(originalStardust); }
            SetGold(1000);
            Present(new OwnedCardDto { CardId = "Cerberus", CopyCount = 1000, UpgradeLevel = 3 });
            Assert.That(Field<Text>("_detailOwnershipText").text, Does.Contain("MAX"));
            Assert.That(Field<Text>("_upgradeButtonLabel").text, Is.EqualTo("MAX"));
            Assert.That(Field<Button>("_upgradeButton").interactable, Is.False);
        }
        private CardDefinitionAsset Asset(string cardId)
        {
            var asset = (CardDefinitionAsset)typeof(OwnedCardsSceneController).GetMethod("ResolveCardAsset", Hidden).Invoke(_controller, new object[] { cardId });
            Assert.That(asset, Is.Not.Null, cardId);
            return asset;
        }
        private OwnedCardDetailModel Model(string cardId, int level) => Model(Asset(cardId), level);
        private OwnedCardDetailModel Model(CardDefinitionAsset asset, int level) =>
            (OwnedCardDetailModel)typeof(OwnedCardsSceneController).GetMethod("BuildDetailModel", Hidden)
                .Invoke(_controller, new object[] { asset, asset.DisplayName, 0, level });
        private static string CellValue(OwnedCardDetailModel model, string label) => model.StatCells.Single(cell => cell.Label == label).Value;
        private void Present(params OwnedCardDto[] cards) => Invoke("PresentOwnedCards", new MeResponse
        { CollectionSummary = new CollectionSummaryDto { OwnedCards = cards } });
        private T Field<T>(string name) => (T)typeof(OwnedCardsSceneController).GetField(name, Hidden).GetValue(_controller);
        private void Set(string name, object value) => typeof(OwnedCardsSceneController).GetField(name, Hidden).SetValue(_controller, value);
        private void Invoke(string name, object value) => typeof(OwnedCardsSceneController).GetMethod(name, Hidden).Invoke(_controller, new[] { value });
        private static void SetGold(long value) => typeof(AccountSessionState).GetField("<ResourceGold>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, value);
    }
}
