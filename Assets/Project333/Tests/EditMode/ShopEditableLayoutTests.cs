using System.Linq;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Shop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class ShopEditableLayoutTests
    {
        private Scene _scene;
        private ShopSceneController _shop;

        [SetUp]
        public void OpenSavedShop()
        {
            _scene = EditorSceneManager.OpenPreviewScene("Assets/Shop_VSlice.unity");
            _shop = _scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<ShopSceneController>(true)).Single();
        }

        [TearDown]
        public void CloseSavedShop() => EditorSceneManager.ClosePreviewScene(_scene);

        [Test]
        public void MerchantFrames_AreSavedAndKeepTheirArtWhenRebound()
        {
            var panels = new[] { "TicketProductPanel", "CardPackProductPanel", "StardustProductPanel", "RewardedTicketProductPanel" };
            var buttons = new[] { "PurchaseTicketButton", "PurchaseCardPackButton", "PurchaseStardustButton", "WatchRewardedAdButton" };
            for (var pass = 0; pass < 2; pass++)
            {
                if (pass == 1) _shop.EnsureEditableHierarchy();
                for (int i = 0; i < panels.Length; i++)
                {
                    var panel = _shop.transform.Find(panels[i]);
                    var image = panel.GetComponent<Image>();
                    Assert.That(image.sprite.name, Is.EqualTo("MerchantPanel"));
                    Assert.That(image.type, Is.EqualTo(Image.Type.Sliced));
                    Assert.That(image.sprite.border, Is.EqualTo(new Vector4(32, 32, 32, 32)));
                    Assert.That(panel.Find("TitleDivider").gameObject.activeSelf, Is.False);
                    var button = panel.Find(buttons[i]).GetComponent<Button>();
                    Assert.That(button.image.sprite.name, Is.EqualTo(i == 3 ? "MerchantAd" : "MerchantBuy"));
                    Assert.That(button.image.sprite.border, Is.EqualTo(new Vector4(36, 20, 36, 20)));
                    Assert.That(button.image.type, Is.EqualTo(Image.Type.Sliced));
                    Assert.That(button.colors.pressedColor, Is.Not.EqualTo(button.colors.normalColor));
                }
            }
        }

        [Test]
        public void SavedScene_ContainsAllFourProductsDedicatedArtAndCalmLayoutWithoutRuntimeInitialization()
        {
            Assert.That(Application.isPlaying, Is.False);
            Assert.That(_shop.ShopVisualVersion, Is.GreaterThanOrEqualTo(4));
            Assert.That(_shop.transform.Find("ShopHeading"), Is.Null, "Obsolete heading must be removed.");
            Assert.That(_shop.transform.Find("ShopFooter"), Is.Null, "Obsolete footer must be removed.");

            var backgroundArt = _shop.transform.Find("Background/ShopBackgroundArt")?.GetComponent<Image>();
            var backgroundLights = _shop.transform.Find("Background/ShopBackgroundArt/ShopBackgroundLights")?.GetComponent<Image>();
            Assert.That(backgroundArt, Is.Not.Null);
            Assert.That(backgroundArt.sprite, Is.SameAs(Resources.Load<Sprite>(ShopSceneController.ShopBackgroundResourcePath)));
            Assert.That(backgroundLights, Is.Not.Null);
            Assert.That(backgroundLights.sprite, Is.SameAs(Resources.Load<Sprite>(ShopSceneController.ShopBackgroundLightsResourcePath)));

            var order = new[] { "TicketProductPanel", "CardPackProductPanel", "StardustProductPanel", "RewardedTicketProductPanel" }
                .Select(name => (RectTransform)_shop.transform.Find(name)).ToArray();
            for (var i = 0; i < order.Length; i++)
            {
                Assert.That(order[i], Is.Not.Null);
                Assert.That(order[i].GetComponent<Outline>(), Is.Null, "Calm flat charcoal panel must not carry an ornate outline.");
                if (i > 0)
                {
                    Assert.That(order[i].anchorMin.x, Is.GreaterThan(order[i - 1].anchorMax.x));
                    Assert.That(order[i].anchorMin.y, Is.EqualTo(order[0].anchorMin.y).Within(.001f));
                    Assert.That(order[i].anchorMax.y, Is.EqualTo(order[0].anchorMax.y).Within(.001f));
                }
            }

            var goldSprite = Resources.Load<Sprite>(AccountWalletView.GoldResourcePath);
            var paidExpectations = new[]
            {
                (Panel: "TicketProductPanel", PriceName: "TicketPriceText", ExpectedPrice: "3", Button: "PurchaseTicketButton"),
                (Panel: "CardPackProductPanel", PriceName: "CardPackPrice", ExpectedPrice: "33", Button: "PurchaseCardPackButton"),
                (Panel: "StardustProductPanel", PriceName: "StardustPrice", ExpectedPrice: "50", Button: "PurchaseStardustButton")
            };
            foreach (var item in paidExpectations)
            {
                var panel = _shop.transform.Find(item.Panel);
                Assert.That(panel.Find(item.Button)?.GetComponent<Button>(), Is.Not.Null);
                var coin = panel.Find("PriceRow/PriceGoldIcon")?.GetComponent<Image>();
                var price = panel.Find("PriceRow/" + item.PriceName)?.GetComponent<Text>();
                Assert.That(coin, Is.Not.Null);
                Assert.That(coin.sprite, Is.SameAs(goldSprite));
                Assert.That(price, Is.Not.Null);
                Assert.That(price.text, Is.EqualTo(item.ExpectedPrice));
            }

            var pack = _shop.transform.Find("CardPackProductPanel");
            Assert.That(pack.Find("CardPackOddsLine1")?.GetComponent<Text>()?.supportRichText, Is.True);
            Assert.That(pack.Find("CardPackOddsLine2")?.GetComponent<Text>()?.supportRichText, Is.True);

            var ad = _shop.transform.Find("RewardedTicketProductPanel");
            Assert.That(ad.Find("AdPriceText"), Is.Null, "Ad reward product must not display a price.");
            Assert.That(ad.Find("PriceRow"), Is.Null, "Ad reward product must not display a gold price row.");
            Assert.That(ad.Find("RewardedRemainingText")?.GetComponent<Text>(), Is.Not.Null);
            Assert.That(ad.Find("WatchRewardedAdButton")?.GetComponent<Button>(), Is.Not.Null);

            var statusBar = _shop.transform.Find("ShopStatusBar");
            Assert.That(statusBar, Is.Not.Null);
            Assert.That(statusBar.gameObject.activeSelf, Is.False, "Idle shop status bar must stay hidden with no empty panel.");
            Assert.That(statusBar.Find("StatusText")?.GetComponent<Text>()?.text, Is.Empty);
        }

        [Test]
        public void RuntimeInitialization_PreservesAuthoredLayoutIconAndSoundComponents()
        {
            var pack = _shop.transform.Find("CardPackProductPanel");
            Assert.That(pack, Is.Not.Null);
            var button = pack.Find("PurchaseCardPackButton").GetComponent<Button>();
            var sound = button.gameObject.AddComponent<ButtonTouchSound>();
            var buttonRect = (RectTransform)button.transform;
            buttonRect.anchorMin = new Vector2(.12f, .11f);
            var title = _shop.transform.Find("TicketProductPanel/ProductTitleText").GetComponent<Text>();
            title.fontSize = 31;
            var icon = _shop.transform.Find("TicketProductPanel/TicketIllustration").GetComponent<Image>();
            var sprite = icon.sprite;
            typeof(ShopSceneController).GetMethod("EnsureShopProducts", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_shop, null);
            var components = _shop.GetComponentsInChildren<Transform>(true).Length;
            for (var i = 0; i < 3; i++)
                typeof(ShopSceneController).GetMethod("EnsureShopProducts", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_shop, null);
            Assert.That(_shop.GetComponentsInChildren<Transform>(true).Length, Is.EqualTo(components));
            Assert.That(button, Is.SameAs(pack.Find("PurchaseCardPackButton").GetComponent<Button>()));
            Assert.That(button.GetComponent<ButtonTouchSound>(), Is.SameAs(sound));
            Assert.That(buttonRect.anchorMin, Is.EqualTo(new Vector2(.12f, .11f)));
            Assert.That(title.fontSize, Is.EqualTo(31));
            Assert.That(icon.sprite, Is.SameAs(sprite));
            // Step 5 & Step 6 public handoff references must stay bound after EnsureShopProducts.
            Assert.That(_shop.PurchaseTicketButton, Is.Not.Null);
            Assert.That(_shop.PurchaseCardPackButton, Is.SameAs(button));
            Assert.That(_shop.PurchaseStardustButton, Is.Not.Null);
            Assert.That(_shop.WatchRewardedAdButton, Is.Not.Null);
            Assert.That(_shop.OpenCardPacksButton, Is.Not.Null);
            Assert.That(_shop.TicketArtworkImage, Is.SameAs(icon));
            Assert.That(_shop.CardPackArtworkImage, Is.Not.Null);
            Assert.That(_shop.StardustArtworkImage, Is.Not.Null);
            Assert.That(_shop.RewardedArtworkImage, Is.Not.Null);
            Assert.That(_shop.BackgroundLightsImage, Is.Not.Null);
        }

        [Test]
        public void StardustProduct_IsPresentOnceAsThirdColumnWithoutOverlap()
        {
            var ensure = typeof(ShopSceneController).GetMethod("EnsureShopProducts", BindingFlags.Instance | BindingFlags.NonPublic);
            ensure.Invoke(_shop, null);
            var panel = (RectTransform)_shop.transform.Find("StardustProductPanel");
            Assert.That(panel, Is.Not.Null);
            Assert.That(panel.Find("PurchaseStardustButton").GetComponent<Button>(), Is.Not.Null);
            Assert.That(panel.Find("PriceRow/StardustPrice").GetComponent<Text>().text, Is.EqualTo("50"));
            Assert.That(panel.Find("StardustArtwork").GetComponent<Image>().sprite,
                Is.SameAs(Resources.Load<Sprite>(ShopSceneController.StardustProductArtResourcePath)));
            var order = new[] { "TicketProductPanel", "CardPackProductPanel", "StardustProductPanel", "RewardedTicketProductPanel" }
                .Select(name => (RectTransform)_shop.transform.Find(name)).ToArray();
            for (var i = 1; i < order.Length; i++)
                Assert.That(order[i].anchorMin.x, Is.GreaterThanOrEqualTo(order[i - 1].anchorMax.x), order[i].name + " must not overlap " + order[i - 1].name);
            var columns = order.Select(rect => (rect.anchorMin, rect.anchorMax)).ToArray();
            ensure.Invoke(_shop, null);
            Assert.That(_shop.transform.Cast<Transform>().Count(child => child.name == "StardustProductPanel"), Is.EqualTo(1));
            for (var i = 0; i < order.Length; i++)
                Assert.That((order[i].anchorMin, order[i].anchorMax), Is.EqualTo(columns[i]), "Once the panel exists, authored positions are kept.");
        }

        [Test]
        public void ReopeningSerializedScene_HasDedicatedFourProductSpritesDistinctFromSharedWalletOriginals()
        {
            var expected = new[]
            {
                (Path: "TicketProductPanel/TicketIllustration", Resource: ShopSceneController.TicketProductArtResourcePath),
                (Path: "CardPackProductPanel/CardPackArtwork", Resource: ShopSceneController.CardPackProductArtResourcePath),
                (Path: "StardustProductPanel/StardustArtwork", Resource: ShopSceneController.StardustProductArtResourcePath),
                (Path: "RewardedTicketProductPanel/TicketIllustration", Resource: ShopSceneController.RewardedAdProductArtResourcePath)
            };
            var loadedSprites = expected.Select(x => Resources.Load<Sprite>(x.Resource)).ToArray();
            Assert.That(loadedSprites.Distinct().Count(), Is.EqualTo(4), "All four shop products must use distinct dedicated sprites.");
            Assert.That(loadedSprites, Has.None.SameAs(Resources.Load<Sprite>(AccountWalletView.TicketResourcePath)));
            Assert.That(loadedSprites, Has.None.SameAs(Resources.Load<Sprite>(AccountWalletView.StardustResourcePath)));

            for (var i = 0; i < expected.Length; i++)
            {
                var image = _shop.transform.Find(expected[i].Path).GetComponent<Image>();
                Assert.That(image.sprite, Is.SameAs(loadedSprites[i]), expected[i].Path);
                Assert.That(image.preserveAspect, Is.True);
                Assert.That(image.color, Is.EqualTo(Color.white));
                Assert.That(image.GetComponentInChildren<ButtonTouchSound>(true), Is.Null);
            }
            var serialized = new SerializedObject(_shop);
            Assert.That(serialized.FindProperty("_purchaseTicketButton").objectReferenceValue, Is.Not.Null);
            Assert.That(_shop.transform.Find("CardPackProductPanel/PurchaseCardPackButton").gameObject.activeSelf, Is.True);
        }

        [Test]
        public void EditorUpgrade_PreservesDirtySceneAndGoldUpdateDoesNotDowngradeIt()
        {
            const string path = "Assets/Shop_VSlice.unity";
            var savedScene = File.ReadAllBytes(path);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var shop = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<ShopSceneController>(true)).Single();
                var ticketTitle = shop.transform.Find("TicketProductPanel/ProductTitleText").GetComponent<Text>();
                ticketTitle.text = "Unsaved custom title";
                var ticketIcon = shop.transform.Find("TicketProductPanel/TicketIllustration").GetComponent<Image>();
                var sprite = ticketIcon.sprite;
                var button = shop.transform.Find("TicketProductPanel/PurchaseTicketButton").GetComponent<Button>();
                var sound = button.GetComponent<ButtonTouchSound>();
                Assert.That(sound, Is.Not.Null, "Preserve the user's existing ticket-button sound.");
                EditorSceneManager.MarkSceneDirty(scene);

                Project333.Editor.Project333ShopVisualBuilder.UpdateCurrentShopLayout();
                Assert.That(scene.isDirty, Is.True);
                Assert.That(ticketTitle.text, Is.EqualTo("Unsaved custom title"));
                Assert.That(ticketIcon.sprite, Is.SameAs(sprite));
                Assert.That(button.GetComponent<ButtonTouchSound>(), Is.SameAs(sound));
                Assert.That(shop.transform.Cast<Transform>().Count(x => x.name == "CardPackProductPanel"), Is.EqualTo(1));
                CollectionAssert.AreEqual(savedScene, File.ReadAllBytes(path), "Do not save over an already-dirty scene.");
                Project333.Editor.Project333ShopVisualBuilder.UpdateShopGoldIcon();
                Assert.That(shop.ShopVisualVersion, Is.GreaterThanOrEqualTo(4));
                CollectionAssert.AreEqual(savedScene, File.ReadAllBytes(path));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void PriceRows_HaveUniformIconToTextGapOnFirstLayoutPass_AcrossAllProducts()
        {
            // Give the preview canvas real bounds and trigger runtime binding once.
            foreach (var canvas in _scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Canvas>(true)).Where(x => x.isRootCanvas))
            {
                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null) scaler.enabled = false;
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.scaleFactor = 1f;
                var rt = (RectTransform)canvas.transform;
                rt.localScale = Vector3.one;
                rt.sizeDelta = new Vector2(1920f, 1080f);
                rt.ForceUpdateRectTransforms();
            }

            _shop.EnsureEditableHierarchy();

            var products = new[]
            {
                (Panel: "TicketProductPanel", PriceName: "TicketPriceText"),
                (Panel: "CardPackProductPanel", PriceName: "CardPackPrice"),
                (Panel: "StardustProductPanel", PriceName: "StardustPrice")
            };

            var iconCorners = new Vector3[4];
            var textCorners = new Vector3[4];
            var gaps = new float[products.Length];

            for (var i = 0; i < products.Length; i++)
            {
                var row = (RectTransform)_shop.transform.Find(products[i].Panel + "/PriceRow");
                var hlg = row.GetComponent<HorizontalLayoutGroup>();
                var icon = (RectTransform)row.Find("PriceGoldIcon");
                var price = row.Find(products[i].PriceName).GetComponent<Text>();

                Assert.That(hlg.childControlWidth, Is.True, products[i].Panel);
                Assert.That(hlg.childControlHeight, Is.True, products[i].Panel);
                Assert.That(price.GetComponent<ContentSizeFitter>(), Is.Null, products[i].Panel);

                // Single immediate layout pass must already align icon & digits with uniform spacing.
                LayoutRebuilder.ForceRebuildLayoutImmediate(row);
                icon.GetWorldCorners(iconCorners);
                price.rectTransform.GetWorldCorners(textCorners);
                gaps[i] = textCorners[0].x - iconCorners[2].x;
                Assert.That(gaps[i], Is.EqualTo(10f).Within(0.5f), products[i].Panel + " gap mismatch");
            }

            Assert.That(gaps[0], Is.EqualTo(gaps[1]).Within(0.25f));
            Assert.That(gaps[1], Is.EqualTo(gaps[2]).Within(0.25f));
        }

        [Test]
        public void OpenCardPacksHeaderButton_UsesMerchantPackOpenThemeIconAndBadge()
        {
            foreach (var canvas in _scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Canvas>(true)).Where(x => x.isRootCanvas))
            {
                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null) scaler.enabled = false;
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.scaleFactor = 1f;
                var rt = (RectTransform)canvas.transform;
                rt.localScale = Vector3.one;
                rt.sizeDelta = new Vector2(1920f, 1080f);
                rt.ForceUpdateRectTransforms();
            }

            _shop.EnsureEditableHierarchy();
            var button = _shop.OpenCardPacksButton;
            Assert.That(button, Is.Not.Null);
            var buttonRect = (RectTransform)button.transform;
            Assert.That(buttonRect.sizeDelta.x, Is.EqualTo(196f).Within(0.5f));
            Assert.That(button.image.sprite?.name, Is.EqualTo("MerchantPackOpen"));
            Assert.That(button.image.type, Is.EqualTo(Image.Type.Sliced));

            var icon = button.transform.Find("PackButtonIcon")?.GetComponent<Image>();
            Assert.That(icon, Is.Not.Null);
            Assert.That(icon.sprite?.name, Is.EqualTo("ShopProduct_CardPack"));
            Assert.That(icon.raycastTarget, Is.False);

            typeof(ShopSceneController).GetMethod("RefreshPackBadge", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_shop, new object[] { 12 });
            var badge = button.transform.Find("PackCountBadge")?.GetComponent<Image>();
            Assert.That(badge, Is.Not.Null);
            Assert.That(badge.sprite?.name, Is.EqualTo("MerchantBadge"));
            Assert.That(badge.type, Is.EqualTo(Image.Type.Sliced));
            Assert.That(badge.GetComponent<LayoutElement>()?.ignoreLayout, Is.True);
            Assert.That(badge.GetComponentInChildren<Text>(true)?.text, Is.EqualTo("12"));
            Assert.That(badge.transform.GetSiblingIndex(), Is.EqualTo(button.transform.childCount - 1));

            LayoutRebuilder.ForceRebuildLayoutImmediate(buttonRect);
            var label = button.transform.GetChild(1).GetComponent<Text>();
            var c1 = new Vector3[4];
            var c2 = new Vector3[4];
            var cBtn = new Vector3[4];
            var cBadge = new Vector3[4];
            icon.rectTransform.GetWorldCorners(c1);
            label.rectTransform.GetWorldCorners(c2);
            buttonRect.GetWorldCorners(cBtn);
            badge.rectTransform.GetWorldCorners(cBadge);
            Assert.That(c2[0].x - c1[2].x, Is.EqualTo(7f).Within(0.5f), "Icon-to-label gap should stay tight and uniform.");
            Assert.That(cBadge[2].x, Is.LessThanOrEqualTo(cBtn[2].x + 0.5f), "Badge must not protrude past button right edge.");
        }
    }
}
