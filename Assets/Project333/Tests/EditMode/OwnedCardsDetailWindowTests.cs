using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Cards;
using Project333.Runtime.Presentation.OwnedCards;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // Landscape owned-card window (user 2026-12-02) on a preview copy of the actual scene. No login or request runs.
    public sealed class OwnedCardsDetailWindowTests
    {
        private Scene _scene;
        private OwnedCardsSceneController _controller;
        private long _originalGold;
        private long _originalStardust;

        [SetUp]
        public void OpenPreviewScene()
        {
            _originalGold = AccountSessionState.ResourceGold;
            _originalStardust = AccountSessionState.Stardust;
            DetailWindowTestAccess.SetGold(100000);
            DetailWindowTestAccess.SetStardust(100000);
            _scene = EditorSceneManager.OpenPreviewScene("Assets/OwnedCards_VSlice.unity");
            _controller = _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<OwnedCardsSceneController>(true)).Single();
            _controller.enabled = false;
            _controller.MaterializeOwnedCardsUiForEditor();
            DetailWindowTestAccess.Present(_controller,
                new OwnedCardDto { CardId = "Kraken", CopyCount = 3, UpgradeLevel = 0 },
                new OwnedCardDto { CardId = "Cerberus", CopyCount = 3, UpgradeLevel = 0 });
        }

        [TearDown]
        public void ClosePreviewScene()
        {
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            DetailWindowTestAccess.SetGold(_originalGold);
            DetailWindowTestAccess.SetStardust(_originalStardust);
        }

        private T Field<T>(string name) => DetailWindowTestAccess.Field<T>(_controller, name);
        private RectTransform Panel => Field<RectTransform>("_detailPanelRoot");

        private RectTransform[] ActiveStatCells() => Panel.Find("StatGrid").Cast<Transform>()
            .Where(child => child.gameObject.activeSelf).Cast<RectTransform>().ToArray();

        // CC-20261213-03: buy copies of the selected card, by rarity price, never beyond what Lv.3 still needs.
        [Test]
        public void CopyPurchaseShowsTheRarityPriceAndStaysWithinTheRemainingNeed()
        {
            DetailWindowTestAccess.SetGold(1000);
            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "Kraken", CopyCount = 40, UpgradeLevel = 0 });
            _controller.SelectCardFromGrid("Kraken"); // Uncommon: 20 gold per copy; 43 - 40 = 3 still needed.
            var button = Field<Button>("_copyPurchaseButton");
            Assert.That(button.gameObject.activeSelf, Is.True);
            Assert.That(button.interactable, Is.True);
            Assert.That(button.GetComponent<Image>().sprite?.name, Is.EqualTo("CopyPurchaseButton_Ready"));
            Assert.That(Field<Image>("_copyPurchaseButtonIcon").sprite?.name, Is.EqualTo("CardCopyIcon"));
            Assert.That(Field<Text>("_copyPurchaseButtonLabel").text, Is.EqualTo("카드 구매"));
            Assert.That(Field<Text>("_copyPurchasePriceText").text, Is.EqualTo("20"));
            Assert.That(_controller.IsCopyPurchasePopupOpen, Is.False);

            _controller.OpenCopyPurchaseFromUi();
            Assert.That(_controller.IsCopyPurchasePopupOpen, Is.True);
            Assert.That(_controller.CopyPurchaseQuantity, Is.EqualTo(1));
            _controller.ChangeCopyPurchaseQuantityFromUi(10);
            Assert.That(_controller.CopyPurchaseQuantity, Is.EqualTo(3), "Never beyond the 3 copies still needed.");
            _controller.ChangeCopyPurchaseQuantityFromUi(-5);
            Assert.That(_controller.CopyPurchaseQuantity, Is.EqualTo(1));
            _controller.SetCopyPurchaseQuantityToMaxFromUi();
            Assert.That(_controller.CopyPurchaseQuantity, Is.EqualTo(3));
            Assert.That(Field<Text>("_copyPurchaseTotalText").text, Is.EqualTo("합계 골드 60 (보유 골드 1000)"));
            Assert.That(Field<Text>("_copyPurchaseInfoText").text, Does.Contain("Lv.3까지 더 필요한 카드 3장 · 장당 골드 20"));
            Assert.That(Field<Button>("_copyPurchaseConfirmButton").interactable, Is.True);

            DetailWindowTestAccess.SetGold(50);
            _controller.SetCopyPurchaseQuantityToMaxFromUi();
            Assert.That(_controller.CopyPurchaseQuantity, Is.EqualTo(2), "Max is what the gold can pay for.");
            _controller.CloseCopyPurchaseFromUi();
            Assert.That(_controller.IsCopyPurchasePopupOpen, Is.False);

            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "Kraken", CopyCount = 43, UpgradeLevel = 0 });
            _controller.SelectCardFromGrid("Kraken");
            Assert.That(button.interactable, Is.False);
            Assert.That(Field<Text>("_copyPurchaseButtonLabel").text, Is.EqualTo("Lv.3 카드 모두 모음"));
        }

        [Test]
        public void BackgroundFollowsRarityAndTriangleHasTwoBrighteningTiers()
        {
            var records = JsonCardDefinitionDatabase.FromJson(Resources.Load<TextAsset>("Project333/Data/cards").text).Cards;
            var shown = DetailWindowTestAccess.EntryIds(_controller);
            var colors = new List<Color>();
            foreach (var rarity in new[] { CardRarity.Common, CardRarity.Uncommon, CardRarity.Rare, CardRarity.Unique, CardRarity.Legendary })
            {
                var record = records.First(card => card.Rarity == rarity && shown.Contains(card.Id));
                _controller.SelectCardFromGrid(record.Id);
                Assert.That(Panel.Find("RarityBadge/RarityText").GetComponent<Text>().text,
                    Is.EqualTo(OwnedCardDetailModel.FormatRarityLabel(rarity)), record.Id);
                var background = Panel.GetComponent<Image>().color;
                colors.Add(background);
                var triangles = Panel.Find("TriangleStage").GetComponentsInChildren<OwnedCardTriangleGraphic>(false);
                Assert.That(triangles.Length, Is.EqualTo(2), "User 2026-12-02: two tiers, not three.");
                var outer = triangles.Single(t => t.name == "OuterTriangle").color;
                var inner = triangles.Single(t => t.name == "InnerTriangle").color;
                Assert.That(outer.grayscale, Is.GreaterThan(background.grayscale), "Outer tier is lighter than the window.");
                Assert.That(inner.grayscale, Is.GreaterThan(outer.grayscale), "Colors brighten toward the center.");
            }

            Assert.That(colors.Distinct().Count(), Is.EqualTo(5), "Grey/green/blue/red/yellow per rarity.");
        }

        [Test]
        public void UnitsAndBuildingsShowTheirBoardVisualAndSpellsShowAnImage()
        {
            foreach (var cardId in new[] { "Kraken", "ManaPond" })
            {
                _controller.SelectCardFromGrid(cardId);
                var idle = Field<Image>("_detailIdleImage");
                Assert.That(idle.gameObject.activeSelf, Is.True, cardId);
                Assert.That(idle.sprite, Is.Not.Null, cardId);
                Assert.That(Field<Image>("_detailArtworkImage").gameObject.activeSelf, Is.False, cardId);
            }

            _controller.SelectCardFromGrid("firebolt");
            Assert.That(Field<Image>("_detailIdleImage").gameObject.activeSelf, Is.False);
            var art = Field<Image>("_detailArtworkImage");
            Assert.That(art.gameObject.activeSelf, Is.True);
            Assert.That(art.transform.parent.name, Is.EqualTo("TriangleStage"));
            Assert.That(CardArtworkLibrary.TryGetArtwork("firebolt", out var expected), Is.True);
            Assert.That(art.sprite, Is.SameAs(expected), "Card artwork stands in until the dedicated spell image is added.");

            // CC-20261219-03 + AG-20261229-06: localized card face on text-free spell art, scaled +30% larger
            // inside the lowered TriangleStage (.252..768) so rendered card height is ~1.30x previous (.3731 -> .4850).
            var face = art.GetComponent<Project333.Runtime.Presentation.Localization.CardLocalizedFaceOverlay>();
            Assert.That(face, Is.Not.Null);
            Assert.That(face.IsActivePilot && face.ActiveCardId == "firebolt", Is.True);
            Assert.That(face.EffectText, Is.Not.Null);
            Assert.That(face.EffectText.text, Is.Not.Empty, "The effect box is filled in.");
            var stage = (RectTransform)Panel.Find("TriangleStage");
            var effectiveSpellHeightFrac = (art.rectTransform.anchorMax.y - art.rectTransform.anchorMin.y) *
                                           (stage.anchorMax.y - stage.anchorMin.y);
            Assert.That(effectiveSpellHeightFrac, Is.EqualTo(0.82f * 0.455f * 1.3f).Within(0.005f),
                "Spell card artwork height must be ~30% larger than previous .82*.455 panel fraction.");
            Assert.That(art.rectTransform.anchorMax.x - art.rectTransform.anchorMin.x, Is.GreaterThanOrEqualTo(0.85f));
            var bar = (RectTransform)Panel.Find("CopyProgressBar");
            var ownership = Field<Text>("_detailOwnershipText").rectTransform;
            var aff = (RectTransform)Panel.Find("AffiliationText");
            var stars = (RectTransform)Panel.Find("LevelStars");
            Assert.That(bar.anchorMax.y, Is.LessThan(ownership.anchorMin.y));
            Assert.That(ownership.anchorMax.y, Is.LessThan(aff.anchorMin.y));
            Assert.That(aff.anchorMax.y, Is.LessThan(stars.anchorMin.y));
            Assert.That(stars.anchorMax.y, Is.LessThan(stage.anchorMin.y));
            Assert.That(stage.anchorMin.y, Is.LessThan(0.28f), "TriangleStage moved lower with tightened bottom stack.");

            _controller.SelectCardFromGrid("Kraken");
            Assert.That(face.IsActivePilot, Is.False, "A unit shows its Idle visual, not the card face.");
            _controller.SelectCardFromGrid("firebolt");
            Assert.That(face.IsActivePilot && face.ActiveCardId == "firebolt", Is.True);
        }

        [TestCase("Kraken", 8)]
        [TestCase("ManaPond", 6)]
        [TestCase("Microreactor", 1)]
        [TestCase("firebolt", 2)]
        [TestCase("SummonTrap", 3)]
        public void StatGridShowsTheTypeSpecificCellCount(string cardId, int expected)
        {
            _controller.SelectCardFromGrid(cardId);
            var cells = ActiveStatCells();
            Assert.That(cells.Length, Is.EqualTo(expected));
            var grid = Panel.Find("StatGrid") as RectTransform;
            var effect = Panel.Find("DetailInfoScroll") as RectTransform;
            Assert.That(effect.anchorMax.y, Is.LessThan(grid.anchorMin.y), "The effect box sits below the stat cells.");
            Assert.That(effect.anchorMin.y, Is.GreaterThan(((RectTransform)Field<Button>("_upgradeButton").transform).anchorMax.y));
        }

        [Test]
        public void CostCellUsesResourceIcons()
        {
            _controller.SelectCardFromGrid("Cerberus");
            var cost = ActiveStatCells().Single(cell => cell.Find("Label").GetComponent<Text>().text == "비용");
            var row = cost.Find("CostRow");
            Assert.That(row.gameObject.activeSelf, Is.True);
            var icons = row.GetComponentsInChildren<RawImage>(false);
            Assert.That(icons.Length, Is.EqualTo(2), "마나 3 + 골드 3");
            Assert.That(icons.All(icon => icon.texture != null), Is.True);
            Assert.That(row.GetComponentsInChildren<Text>(false).Select(text => text.text).ToArray(), Is.EqualTo(new[] { "3", "+", "3" }));
        }

        [Test]
        public void LevelUpButtonShowsIncreaseGoldAndArrowOnlyWhenReady()
        {
            _controller.SelectCardFromGrid("Kraken");
            var button = Field<Button>("_upgradeButton");
            Assert.That(button.interactable, Is.True);
            Assert.That(Field<Text>("_upgradeButtonLabel").text, Is.EqualTo("Level Up"));
            Assert.That(Field<Text>("_upgradeIncreaseText").text, Is.EqualTo("공격력+1 체력+1"), "User 2026-12-11 standard Lv.1 gain.");
            Assert.That(Field<Text>("_upgradeGoldText").text, Is.EqualTo("10")); // 2026-12-13 Lv.1 cost.
            Assert.That(Field<Text>("_upgradeStardustText").text, Is.EqualTo("1"));
            Assert.That(Field<RectTransform>("_upgradeArrowBadge").gameObject.activeSelf, Is.True);
            var readyImage = button.GetComponent<Image>();
            Assert.That(readyImage.sprite, Is.Not.Null);
            Assert.That(readyImage.sprite.name, Is.EqualTo("LevelUpButton_Ready"), "Ready button uses Clean Soft Bevel sprite.");
            Assert.That(readyImage.type, Is.EqualTo(Image.Type.Sliced));
            Assert.That(button.transition, Is.EqualTo(Selectable.Transition.SpriteSwap));
            Assert.That(button.spriteState.pressedSprite?.name, Is.EqualTo("LevelUpButton_Pressed"));
            Assert.That(button.spriteState.disabledSprite?.name, Is.EqualTo("LevelUpButton_Disabled"));
            Assert.That(Field<RectTransform>("_upgradeArrowBadge").GetComponent<Image>().sprite?.name, Is.EqualTo("LevelUpButton_Arrow"));
            var glowRect = (RectTransform)button.transform.Find("ReadyGlow");
            Assert.That(glowRect.offsetMin.x, Is.EqualTo(-2f).Within(.1f), "Outer glow hugs the 14 px sprite margin (14 - 16 = -2).");
            Assert.That(glowRect.offsetMax.x, Is.EqualTo(2f).Within(.1f));
            Assert.That(Field<Text>("_detailOwnershipText").text, Is.EqualTo("보유 카드 3 / 3"));
            Assert.That(Field<Text>("_detailLevelText").text, Is.EqualTo("Lv.0"));

            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "Kraken", CopyCount = 2, UpgradeLevel = 0 });
            Assert.That(button.interactable, Is.False);
            Assert.That(Field<Text>("_upgradeButtonLabel").text, Is.EqualTo("카드 부족"));
            Assert.That(Field<RectTransform>("_upgradeArrowBadge").gameObject.activeSelf, Is.False);
            var blockedImage = button.GetComponent<Image>();
            Assert.That(blockedImage.sprite?.name, Is.EqualTo("LevelUpButton_Disabled"), "Blocked button uses grey Clean Soft Bevel sprite.");

            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "Kraken", CopyCount = 2, UpgradeLevel = 3 });
            Assert.That(Field<Text>("_upgradeButtonLabel").text, Is.EqualTo("MAX"));
            Assert.That(Field<Text>("_upgradeIncreaseText").gameObject.activeSelf, Is.False);
            Assert.That(Field<RectTransform>("_upgradeGoldRow").gameObject.activeSelf, Is.False);
            Assert.That(Field<Text>("_detailLevelText").text, Is.EqualTo("Lv.3"));
        }

        [Test]
        public void ArrowsMoveThroughTheCollectionAndFollowThePage()
        {
            var entries = DetailWindowTestAccess.EntryIds(_controller);
            Assert.That(entries.Count, Is.GreaterThan(13));
            _controller.SelectCardFromGrid(entries[0]);
            var previous = Field<Button>("_detailPreviousCardButton");
            var next = Field<Button>("_detailNextCardButton");
            Assert.That(previous.gameObject.activeSelf, Is.False);
            Assert.That(next.gameObject.activeSelf, Is.True);
            next.onClick.Invoke();
            Assert.That(Field<string>("_selectedCardId"), Is.EqualTo(entries[1]));
            Assert.That(previous.gameObject.activeSelf, Is.True);

            _controller.SelectCardFromGrid(entries[9]);
            next.onClick.Invoke();
            Assert.That(Field<string>("_selectedCardId"), Is.EqualTo(entries[10]));
            Assert.That(Field<int>("_currentPageIndex"), Is.EqualTo(1), "The gallery page follows the shown card.");
            Assert.That(_controller.IsCardDetailOpen, Is.True);
            previous.onClick.Invoke();
            Assert.That(Field<string>("_selectedCardId"), Is.EqualTo(entries[9]));
            Assert.That(Field<int>("_currentPageIndex"), Is.Zero);

            _controller.SelectCardFromGrid(entries[entries.Count - 1]);
            Assert.That(next.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void WindowHasRoundedCornersAndTwoToneBezel()
        {
            _controller.SelectCardFromGrid("Kraken");
            var panelImage = Panel.GetComponent<Image>();
            Assert.That(panelImage.sprite, Is.Not.Null, "User 2026-12-02: rounded corners, not a square window.");
            Assert.That(panelImage.type, Is.EqualTo(Image.Type.Sliced));
            Assert.That(panelImage.sprite.border.x, Is.GreaterThanOrEqualTo(30f));
            var squareOutline = Panel.GetComponent<Outline>();
            Assert.That(squareOutline == null || !squareOutline.enabled, Is.True);

            var outer = Panel.Find("WindowFrameOuter").GetComponent<Image>();
            var inner = Panel.Find("WindowFrameInner").GetComponent<Image>();
            Assert.That(outer.gameObject.activeSelf && inner.gameObject.activeSelf, Is.True);
            Assert.That(outer.sprite, Is.Not.Null);
            Assert.That(outer.raycastTarget || inner.raycastTarget, Is.False);
            Assert.That(outer.color.grayscale, Is.LessThan(panelImage.color.grayscale), "Dark outer band.");
            Assert.That(inner.color.grayscale, Is.GreaterThan(panelImage.color.grayscale), "Light inner rim.");

            var button = Field<Button>("_upgradeButton").GetComponent<Image>();
            Assert.That(button.sprite, Is.Not.Null);
            Assert.That(button.type, Is.EqualTo(Image.Type.Sliced));
            Assert.That(button.transform.Find("ButtonFrame"), Is.Not.Null);
            Assert.That(ActiveStatCells().All(cell => cell.GetComponent<Image>().sprite != null), Is.True, "Cells match the rounded window.");
        }

        [Test]
        public void RoundedSpritesAreTransparentOutsideCornersAndRingsAreHollow()
        {
            var filled = OwnedCardRoundedSprites.Filled(10).texture;
            Assert.That(filled.GetPixel(0, 0).a, Is.Zero, "Corner pixel is outside the curve.");
            Assert.That(filled.GetPixel(filled.width / 2, filled.height / 2).a, Is.EqualTo(1f).Within(.01f));
            Assert.That(filled.GetPixel(0, filled.height / 2).a, Is.GreaterThan(.45f), "Straight edges reach the border.");

            var ring = OwnedCardRoundedSprites.Ring(10, 3).texture;
            Assert.That(ring.GetPixel(ring.width / 2, ring.height / 2).a, Is.Zero, "Ring center stays transparent.");
            Assert.That(ring.GetPixel(1, ring.height / 2).a, Is.EqualTo(1f).Within(.01f));
            Assert.That(OwnedCardRoundedSprites.Ring(10, 3), Is.SameAs(OwnedCardRoundedSprites.Ring(10, 3)), "Sprites are cached.");
        }

        [Test]
        public void UpgradedStatShowsBaseAndGreenGainAndTypeChip()
        {
            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "Cerberus", CopyCount = 1, UpgradeLevel = 2 });
            _controller.SelectCardFromGrid("Cerberus");
            var hp = ActiveStatCells().Single(cell => cell.Find("Label").GetComponent<Text>().text == "체력").Find("Value").GetComponent<Text>();
            Assert.That(hp.text, Is.EqualTo("69(66<color=#7CFF7C>+3</color>)"), "Cerberus Lv.2 HP +1+2 (user 2026-12-11)");
            Assert.That(hp.supportRichText, Is.True);
            Assert.That(Panel.Find("CardTypeChip/TypeText").GetComponent<Text>().text, Is.EqualTo("유닛"));
            _controller.SelectCardFromGrid("SummonTrap");
            Assert.That(Panel.Find("CardTypeChip/TypeText").GetComponent<Text>().text, Is.EqualTo("마법 · 트랩"));
        }

        [Test]
        public void EffectBoxUsesLargerStyledText()
        {
            _controller.SelectCardFromGrid("firebolt");
            var meta = Field<Text>("_detailMetaText");
            Assert.That(meta.supportRichText, Is.True);
            Assert.That(meta.fontSize, Is.EqualTo(OwnedCardEffectTextFormatter.BodySize));
            Assert.That(meta.text, Does.Contain("<size=" + OwnedCardEffectTextFormatter.HeaderSize + ">"));
            Assert.That(meta.text, Does.Contain(OwnedCardEffectTextFormatter.DamageColor));
        }

        [Test]
        public void UnitsAreFittedToTheTriangleWithAGroundShadow()
        {
            var heights = new List<float>();
            foreach (var cardId in new[] { "Kraken", "Goblin", "RedDragon" })
            {
                _controller.SelectCardFromGrid(cardId);
                var idle = Field<Image>("_detailIdleImage").rectTransform;
                var stage = Panel.Find("TriangleStage") as RectTransform;
                var asset = DetailWindowTestAccess.Asset(_controller, cardId);
                Assert.That(DetailWindowTestAccess.TryGetIdleBodyBounds(asset.BoardAnimatorController.name, cardId, out var body), Is.True, cardId);
                // Body height as a share of the stage height, from the fitted cell anchors.
                heights.Add((idle.anchorMax.y - idle.anchorMin.y) * body.height);
                Assert.That(Panel.Find("TriangleStage/IdleGroundShadow").gameObject.activeSelf, Is.True, cardId);
                Assert.That(stage.Find("IdleGroundShadow").GetSiblingIndex(), Is.LessThan(stage.Find("IdleVisual").GetSiblingIndex()));
            }

            foreach (var height in heights)
                Assert.That(height, Is.EqualTo(heights.Max()).Within(.2f), "Units share a similar on-screen body height.");
            _controller.SelectCardFromGrid("firebolt");
            Assert.That(Panel.Find("TriangleStage/IdleGroundShadow").gameObject.activeSelf, Is.False);
        }

        [Test]
        public void ReadyGlowShowsOnlyWhenLevelUpIsPossible()
        {
            _controller.SelectCardFromGrid("Kraken");
            var glow = Field<Image>("_upgradeReadyGlow");
            Assert.That(glow.gameObject.activeSelf, Is.True);
            Assert.That(glow.GetComponent<OwnedCardGlowPulse>(), Is.Not.Null);
            Assert.That(OwnedCardGlowPulse.AlphaAt(.4f, .18f, .7f, 1.6f), Is.EqualTo(.7f).Within(.001f));
            Assert.That(OwnedCardGlowPulse.AlphaAt(1.2f, .18f, .7f, 1.6f), Is.EqualTo(.18f).Within(.001f));
            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "Kraken", CopyCount = 1, UpgradeLevel = 0 });
            Assert.That(glow.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void StatusLineIsTransient()
        {
            _controller.SelectCardFromGrid("Kraken");
            var status = Panel.Find("DetailStatusText").GetComponent<Text>();
            DetailWindowTestAccess.Call(_controller, "SetStatus", "테스트 안내");
            Assert.That(status.color.a, Is.GreaterThan(0f));
            typeof(OwnedCardsSceneController).GetField("_detailStatusVisibleUntil", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_controller, 0f);
            DetailWindowTestAccess.Call(_controller, "RefreshDetailStatusVisibility");
            Assert.That(status.color.a, Is.Zero, "Idle messages fade out instead of staying under the button.");
        }

        [Test]
        public void HoldingTheTriangleStageOpensTheSharedCardPreview()
        {
            _controller.SelectCardFromGrid("Kraken");
            var stage = Panel.Find("TriangleStage");
            var area = stage.Find("HoldPreviewArea");
            Assert.That(area, Is.Not.Null);
            Assert.That(area.GetSiblingIndex(), Is.EqualTo(stage.childCount - 1), "The hit area covers the unit and spell image.");
            Assert.That(area.GetComponent<Image>().raycastTarget, Is.True);
            var hold = area.GetComponent<Project333.Runtime.Presentation.Draft.CardHoldPreview>();
            Assert.That(hold, Is.Not.Null);
            try
            {
                DetailWindowTestAccess.Call(_controller, "ShowDetailHoldPreview", hold);
                Assert.That(Project333.Runtime.Presentation.Draft.DeckCardPreviewOverlay.IsVisibleFor(hold), Is.True);
            }
            finally
            {
                hold.CancelHold();
            }

            Assert.That(Project333.Runtime.Presentation.Draft.DeckCardPreviewOverlay.IsVisibleFor(hold), Is.False);
        }

        [Test]
        public void TypeChipSitsLeftOfRarityAndLabelsAreLarger()
        {
            _controller.SelectCardFromGrid("Kraken");
            var chip = (RectTransform)Panel.Find("CardTypeChip");
            var badge = (RectTransform)Panel.Find("RarityBadge");
            Assert.That(chip.anchorMax.x, Is.LessThanOrEqualTo(badge.anchorMin.x), "User 2026-12-02: type chip left of rarity.");
            Assert.That(chip.anchorMin.y, Is.EqualTo(badge.anchorMin.y).Within(.001f));
            Assert.That(ActiveStatCells().All(cell => cell.Find("Label").GetComponent<Text>().fontSize == 22), Is.True);
        }

        [Test]
        public void LevelStarsReflectUpgradeLevelAndHideForNonUpgradeableCards()
        {
            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "Kraken", CopyCount = 3, UpgradeLevel = 2 });
            _controller.SelectCardFromGrid("Kraken");
            var starsRoot = (RectTransform)Panel.Find("LevelStars");
            Assert.That(starsRoot, Is.Not.Null);
            Assert.That(starsRoot.gameObject.activeSelf, Is.True);
            Assert.That(Field<Text>("_detailLevelText").gameObject.activeSelf, Is.False, "User 2026-12-28: Lv.N label is hidden; show stars only.");
            var stageRect = (RectTransform)Panel.Find("TriangleStage");
            Assert.That(starsRoot.anchorMax.y, Is.LessThanOrEqualTo(stageRect.anchorMin.y + .005f), "Stars sit beneath the stage.");
            var stars = Field<Text[]>("_detailLevelStars");
            Assert.That(stars.Length, Is.EqualTo(CardUpgradeRules.MaxLevel));
            Assert.That(stars[0].color.a, Is.EqualTo(1f).Within(.01f));
            Assert.That(stars[1].color.a, Is.EqualTo(1f).Within(.01f));
            Assert.That(stars[2].color.a, Is.LessThan(.5f));

            _controller.SelectCardFromGrid("Microreactor");
            Assert.That(starsRoot.gameObject.activeSelf, Is.False, "Non-upgradeable cards hide Lv.3 stars.");
        }

        [Test]
        public void CompletedCopyProgressBarTurnsGreenWithShimmer()
        {
            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "Kraken", CopyCount = 2, UpgradeLevel = 0 });
            _controller.SelectCardFromGrid("Kraken");
            var fill = Field<RectTransform>("_detailCopyProgressFill");
            var shimmer = Field<RectTransform>("_detailCopyProgressShimmer");
            Assert.That(shimmer.gameObject.activeSelf, Is.False);
            Assert.That(fill.GetComponent<Image>().color.r, Is.GreaterThan(.9f), "Incomplete bar stays yellow.");

            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "Kraken", CopyCount = 3, UpgradeLevel = 0 });
            Assert.That(shimmer.gameObject.activeSelf, Is.True, "Completed bar plays shimmer.");
            var green = fill.GetComponent<Image>().color;
            Assert.That(green.g, Is.GreaterThan(green.r * 1.5f), "Completed bar turns green.");
            Assert.That(OwnedCardProgressShimmer.NormalizedCenterAt(.4f, .95f, .95f, .28f), Is.InRange(-0.28f, 1.28f));
        }

        [Test]
        public void EffectScrollHintUpgradeWaveAndKeywordHoldAreWired()
        {
            _controller.SelectCardFromGrid("ElfElder");
            Assert.That(Panel.Find("DetailInfoScroll/ScrollHintOverlay"), Is.Not.Null);
            Assert.That(OwnedCardsSceneController.ShouldShowEffectScrollHint(300f, 120f, 1f), Is.True);
            Assert.That(OwnedCardsSceneController.ShouldShowEffectScrollHint(300f, 120f, 0f), Is.False);
            Assert.That(OwnedCardsSceneController.ShouldShowEffectScrollHint(100f, 120f, 1f), Is.False);

            var waveRoot = Panel.Find("TriangleStage/UpgradeWaveRoot");
            Assert.That(waveRoot, Is.Not.Null);
            Assert.That(waveRoot.gameObject.activeSelf, Is.False);
            Assert.That(waveRoot.Find("WaveRingPrimary"), Is.Not.Null);
            Assert.That(waveRoot.Find("WaveRingSecondary"), Is.Not.Null);
            Assert.That(waveRoot.Find("WaveGlow"), Is.Not.Null);

            var meta = Field<Text>("_detailMetaText");
            Assert.That(meta.raycastTarget, Is.True);
            var keywordHold = meta.GetComponent<OwnedCardKeywordHoldPreview>();
            Assert.That(keywordHold, Is.Not.Null);
            var ranges = new List<Vector2Int>();
            OwnedCardEffectTextFormatter.FindHighlightedKeywordRanges(meta.text, ranges);
            Assert.That(ranges.Count, Is.GreaterThanOrEqualTo(2), "ElfElder highlights 관통 and 속공.");
            try
            {
                DetailWindowTestAccess.Call(_controller, "ShowDetailHoldPreview", keywordHold);
                Assert.That(Project333.Runtime.Presentation.Draft.DeckCardPreviewOverlay.IsVisibleFor(keywordHold), Is.True);
            }
            finally
            {
                keywordHold.CancelHold();
            }
            Assert.That(Project333.Runtime.Presentation.Draft.DeckCardPreviewOverlay.IsVisibleFor(keywordHold), Is.False);
        }

        [Test]
        public void CopyBarShowsTheFullTrackBehindTheFill()
        {
            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "Kraken", CopyCount = 9, UpgradeLevel = 1 });
            _controller.SelectCardFromGrid("Kraken");
            var track = (RectTransform)Panel.Find("CopyProgressBar");
            Assert.That(track.gameObject.activeSelf, Is.True);
            Assert.That(track.GetComponent<Image>().color.a, Is.GreaterThanOrEqualTo(.4f), "The 100% track stays visible.");
            Assert.That(track.Find("TrackOutline").GetComponent<Image>().color.a, Is.GreaterThan(.4f));
            var fill = (RectTransform)track.Find("Fill");
            Assert.That(fill.anchorMax.x, Is.EqualTo(9f / 10f).Within(.001f)); // Lv.2 needs 10 copies since 2026-12-13.
            Assert.That(fill.GetSiblingIndex(), Is.GreaterThan(track.Find("TrackOutline").GetSiblingIndex()));
            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "Kraken", CopyCount = 0, UpgradeLevel = 1 });
            Assert.That(fill.gameObject.activeSelf, Is.False, "No sliver for zero copies.");
            Assert.That(track.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void LevelUpIncreaseAndCostShareOneLargerLine()
        {
            _controller.SelectCardFromGrid("Kraken");
            var increase = Field<Text>("_upgradeIncreaseText");
            var gold = Field<Text>("_upgradeGoldText");
            var row = Field<RectTransform>("_upgradeGoldRow");
            Assert.That(increase.transform.parent, Is.SameAs(row), "User 2026-12-02: increase and cost on one line.");
            Assert.That(gold.transform.parent, Is.SameAs(row));
            Assert.That(increase.transform.GetSiblingIndex(), Is.LessThan(gold.transform.GetSiblingIndex()));
            // Two-stat unit gains (user 2026-12-11) use the existing long-gain step-down; the gold amount stays 30.
            Assert.That(increase.fontSize, Is.EqualTo(20)); // Steps further down since the Stardust cost shares the line (2026-12-12).
            Assert.That(gold.fontSize, Is.EqualTo(30));
            Assert.That(row.Find("ServerGoldIcon").GetComponent<LayoutElement>().preferredWidth, Is.EqualTo(40f));
            Assert.That(Field<Button>("_upgradeButton").transform.Find("IncreaseText"), Is.Null, "No leftover second line.");
        }

        [TestCase(0, 3, "공격력+1 체력+1")]
        [TestCase(2, 333, "공격력+3 체력+3")]
        public void LevelUpTwoStatGainAndCostFitInsideTheButton(int level, int copies, string expectedGain)
        {
            // User 2026-12-11: standard units gain ATK and HP together, so the merged gain + gold line is longer.
            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "Kraken", CopyCount = copies, UpgradeLevel = level });
            _controller.SelectCardFromGrid("Kraken");
            var increase = Field<Text>("_upgradeIncreaseText");
            Assert.That(increase.text, Is.EqualTo(expectedGain));
            var row = Field<RectTransform>("_upgradeGoldRow");
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(row);
            Assert.That(row.rect.width, Is.GreaterThan(0f));
            Assert.That(LayoutUtility.GetPreferredWidth(row), Is.LessThanOrEqualTo(row.rect.width),
                "Gain, gold icon and cost must stay on one line inside the Level Up button.");
        }

        [Test]
        public void LevelUpArrowSitsRightOfTheTitleOnTheSameLine()
        {
            _controller.SelectCardFromGrid("Kraken");
            var arrow = Field<RectTransform>("_upgradeArrowBadge");
            var title = Field<Text>("_upgradeButtonLabel");
            Assert.That(arrow.gameObject.activeSelf, Is.True);
            var titleRect = title.rectTransform;
            var titleCenterY = (titleRect.anchorMin.y + titleRect.anchorMax.y) * .5f;
            Assert.That(arrow.anchorMin.y, Is.EqualTo(titleCenterY).Within(.001f), "Same line as 'Level Up'.");
            var titleRight = titleRect.anchoredPosition.x + title.preferredWidth * .5f;
            Assert.That(arrow.anchoredPosition.x - arrow.sizeDelta.x * .5f, Is.GreaterThan(titleRight), "Right of the text, not overlapping.");
            Assert.That(titleRect.anchoredPosition.x, Is.EqualTo(0f), "User 2026-12-02: Level Up text stays centered.");
            Assert.That(arrow.anchoredPosition.x - arrow.sizeDelta.x * .5f - titleRight, Is.EqualTo(1f).Within(.01f), "User 2026-12-02: 1-unit gap.");
            Assert.That(arrow.sizeDelta.x, Is.EqualTo(30f), "User 2026-12-02: arrow 30.");
        }

        [Test]
        public void RetiredFlipTableObjectsStayHidden()
        {
            _controller.SelectCardFromGrid("Kraken");
            var artwork = Field<Image>("_detailArtworkImage");
            foreach (var name in new[] { "UpgradeTableBack", "ArtworkFlipHitArea", "AttackValueText", "HpValueText" })
            {
                var legacy = artwork.transform.Find(name);
                if (legacy != null) Assert.That(legacy.gameObject.activeSelf, Is.False, name);
            }

            var flip = artwork.GetComponent<Button>();
            if (flip != null) Assert.That(flip.enabled, Is.False);
        }
    }

    public sealed class OwnedCardsDetailWindowRuntimeTests
    {
        private OwnedCardsSceneController _controller;

        [UnitySetUp]
        public IEnumerator EnterActualSceneWithoutAccountRequests()
        {
            var scene = EditorSceneManager.OpenScene("Assets/OwnedCards_VSlice.unity", OpenSceneMode.Single);
            _controller = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<OwnedCardsSceneController>(true)).Single();
            _controller.enabled = false;
            yield return new EnterPlayMode();
            _controller = Object.FindFirstObjectByType<OwnedCardsSceneController>();
            Assert.That(_controller.enabled, Is.False, "Disable account OnEnable; test only the actual scene's presentation.");
            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "Kraken", CopyCount = 1, UpgradeLevel = 0 });
            _controller.SelectCardFromGrid("Kraken");
            yield return PlayerLoopFrames.Next();
        }

        [UnityTearDown]
        public IEnumerator LeavePlayMode()
        {
            if (UnityEngine.Application.isPlaying) yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator IdleAnimationPlaysInTheTriangle()
        {
            var renderer = DetailWindowTestAccess.Field<SpriteRenderer>(_controller, "_detailIdleSpriteRenderer");
            var animator = DetailWindowTestAccess.Field<Animator>(_controller, "_detailIdleAnimator");
            Assert.That(renderer, Is.Not.Null);
            Assert.That(animator.runtimeAnimatorController, Is.Not.Null);
            Assert.That(renderer.color.a, Is.Zero, "The animated SpriteRenderer only drives the UI image.");
            var seen = new HashSet<Sprite>();
            var deadline = Time.realtimeSinceStartup + 2f;
            while (seen.Count < 2 && Time.realtimeSinceStartup < deadline)
            {
                if (renderer.sprite != null) seen.Add(renderer.sprite);
                yield return PlayerLoopFrames.Next();
            }

            Assert.That(seen.Count, Is.GreaterThanOrEqualTo(2), "Idle frames advance.");
            DetailWindowTestAccess.Call(_controller, "SyncDetailIdleSprite");
            Assert.That(DetailWindowTestAccess.Field<Image>(_controller, "_detailIdleImage").sprite, Is.SameAs(renderer.sprite));
        }

        [UnityTest]
        public IEnumerator OpeningScalesInAndSettles()
        {
            _controller.CloseCardDetailFromUi();
            _controller.SelectCardFromGrid("Kraken");
            var panel = DetailWindowTestAccess.Field<RectTransform>(_controller, "_detailPanelRoot");
            Assert.That(panel.localScale.x, Is.LessThan(1f), "The window grows in when it opens.");
            yield return WaitRealtime(.4f);
            Assert.That(panel.localScale, Is.EqualTo(Vector3.one));
            Assert.That(panel.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));
            Assert.That(panel.anchoredPosition, Is.EqualTo(Vector2.zero));
        }

        [UnityTest]
        public IEnumerator UpgradeCelebrationRaisesTheGainAndResets()
        {
            yield return WaitRealtime(.3f);
            var before = DetailWindowTestAccess.Field<OwnedCardDetailModel>(_controller, "_detailModel");
            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "Kraken", CopyCount = 1, UpgradeLevel = 1 });
            var after = DetailWindowTestAccess.Field<OwnedCardDetailModel>(_controller, "_detailModel");
            DetailWindowTestAccess.Call(_controller, "PlayUpgradeCelebration", before, after);
            yield return PlayerLoopFrames.Next();
            yield return PlayerLoopFrames.Next();
            var panel = DetailWindowTestAccess.Field<RectTransform>(_controller, "_detailPanelRoot");
            var floats = panel.Find("StatGrid").GetComponentsInChildren<Text>(false).Where(text => text.name == "UpgradeFloat").ToArray();
            Assert.That(floats.Select(text => text.text).ToArray(), Is.EqualTo(new[] { "+1", "+1" }), "Kraken Lv.0 → Lv.1: ATK +1 and HP +1 (user 2026-12-11).");
            Assert.That(DetailWindowTestAccess.Field<Text>(_controller, "_detailLevelText").rectTransform.localScale.x, Is.GreaterThan(1f));
            yield return WaitRealtime(1.1f);
            Assert.That(floats.All(text => !text.gameObject.activeSelf), Is.True);
            Assert.That(DetailWindowTestAccess.Field<Text>(_controller, "_detailLevelText").rectTransform.localScale, Is.EqualTo(Vector3.one));
        }

        [UnityTest]
        public IEnumerator TappingTheStagePlaysAttackOnceThenIdle()
        {
            yield return WaitRealtime(.3f);
            var animator = DetailWindowTestAccess.Field<Animator>(_controller, "_detailIdleAnimator");
            DetailWindowTestAccess.Call(_controller, "OnDetailStageTapped");
            yield return PlayerLoopFrames.Next();
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Attack"), Is.True, "A short tap plays Attack.");
            yield return WaitRealtime(2.5f);
            Assert.That(animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), Is.True, "Then it returns to Idle.");
        }

        [UnityTest]
        public IEnumerator TappingABuildingDoesNothing()
        {
            DetailWindowTestAccess.Present(_controller, new OwnedCardDto { CardId = "ManaPond", CopyCount = 1, UpgradeLevel = 0 });
            _controller.SelectCardFromGrid("ManaPond");
            yield return WaitRealtime(.3f);
            Assert.That(DetailWindowTestAccess.Call(_controller, "PlayDetailTapAnimation"), Is.Null, "User 2026-12-02: units only.");
            yield return PlayerLoopFrames.Next();
            Assert.That(DetailWindowTestAccess.Field<Animator>(_controller, "_detailIdleAnimator").GetCurrentAnimatorStateInfo(0).IsName("BeAttacked"), Is.False);
        }

        private static IEnumerator WaitRealtime(float seconds)
        {
            var end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return PlayerLoopFrames.Next();
        }
    }

    internal static class DetailWindowTestAccess
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        internal static T Field<T>(OwnedCardsSceneController controller, string name) =>
            (T)typeof(OwnedCardsSceneController).GetField(name, Hidden).GetValue(controller);

        internal static object Call(OwnedCardsSceneController controller, string name, params object[] args) =>
            typeof(OwnedCardsSceneController).GetMethod(name, Hidden).Invoke(controller, args);

        internal static void Present(OwnedCardsSceneController controller, params OwnedCardDto[] cards) =>
            Call(controller, "PresentOwnedCards", new MeResponse { CollectionSummary = new CollectionSummaryDto { OwnedCards = cards } });

        internal static IReadOnlyList<string> EntryIds(OwnedCardsSceneController controller)
        {
            var entries = (IEnumerable)typeof(OwnedCardsSceneController).GetField("_cardGridEntries", Hidden).GetValue(controller);
            var ids = new List<string>();
            foreach (var entry in entries)
                ids.Add((string)entry.GetType().GetProperty("CardId").GetValue(entry));
            return ids;
        }

        internal static CardDefinitionAsset Asset(OwnedCardsSceneController controller, string cardId) =>
            (CardDefinitionAsset)Call(controller, "ResolveCardAsset", cardId);

        internal static bool TryGetIdleBodyBounds(string controllerName, string cardId, out Rect bounds)
        {
            var args = new object[] { controllerName, cardId, null };
            var found = (bool)typeof(OwnedCardsSceneController).GetMethod("TryGetIdleBodyBounds", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
            bounds = (Rect)args[2];
            return found;
        }

        internal static void SetGold(long value) =>
            typeof(AccountSessionState).GetField("<ResourceGold>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, value);

        internal static void SetStardust(long value) =>
            typeof(AccountSessionState).GetField("<Stardust>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, value);
    }
}
