using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.OwnedCards;
using Project333.Runtime.Presentation.PackOpening;
using Project333.Runtime.Presentation.Shop;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class CommonBackButtonTests
    {
        private const BindingFlags HiddenInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void CommonBackButtonSprites_LoadFromResourcesAt256x256()
        {
            var normal = CommonBackButtonPresenter.LoadNormalSprite();
            var pressed = CommonBackButtonPresenter.LoadPressedSprite();

            Assert.That(normal, Is.Not.Null);
            Assert.That(pressed, Is.Not.Null);
            Assert.That(normal, Is.Not.SameAs(pressed));
            Assert.That(normal.texture.width, Is.EqualTo(256));
            Assert.That(normal.texture.height, Is.EqualTo(256));
            Assert.That(pressed.texture.width, Is.EqualTo(256));
            Assert.That(pressed.texture.height, Is.EqualTo(256));
        }

        [Test]
        public void CommonBackButtonPresenter_SwapsSpriteOnPressAndIgnoresWhenDisabled()
        {
            var root = new GameObject("BackBtnTestRoot", typeof(RectTransform));
            try
            {
                var btnGo = new GameObject("BackButton", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(root.transform, false);
                var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                labelGo.transform.SetParent(btnGo.transform, false);
                labelGo.GetComponent<Text>().text = "뒤로";

                var button = btnGo.GetComponent<Button>();
                var presenter = CommonBackButtonPresenter.Apply(button, (RectTransform)root.transform);

                Assert.That(presenter, Is.Not.Null);
                Assert.That(labelGo.activeSelf, Is.False, "Legacy text label must be hidden.");
                var rt = (RectTransform)btnGo.transform;
                Assert.That(rt.anchorMin, Is.EqualTo(new Vector2(0f, 1f)));
                Assert.That(rt.anchorMax, Is.EqualTo(new Vector2(0f, 1f)));
                Assert.That(rt.pivot, Is.EqualTo(new Vector2(0f, 1f)));
                Assert.That(rt.anchoredPosition, Is.EqualTo(CommonBackButtonPresenter.UnifiedPosition));
                Assert.That(rt.sizeDelta, Is.EqualTo(CommonBackButtonPresenter.UnifiedSize));

                var img = btnGo.GetComponent<Image>();
                Assert.That(img.sprite, Is.SameAs(presenter.NormalSprite));

                var pointer = new PointerEventData(null);
                presenter.OnPointerDown(pointer);
                Assert.That(presenter.IsPressedVisualActive, Is.True);
                Assert.That(img.sprite, Is.SameAs(presenter.PressedSprite));

                presenter.OnPointerUp(pointer);
                Assert.That(presenter.IsPressedVisualActive, Is.False);
                Assert.That(img.sprite, Is.SameAs(presenter.NormalSprite));

                button.interactable = false;
                presenter.ApplyVisualStateImmediate();
                presenter.OnPointerDown(pointer);
                Assert.That(presenter.IsPressedVisualActive, Is.False);
                Assert.That(img.sprite, Is.SameAs(presenter.NormalSprite));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void CommonBackButtonPresenter_ClearsStuckCanvasRendererTintFromDisabledColorTint()
        {
            var root = new GameObject("StuckTintRoot", typeof(RectTransform), typeof(CanvasGroup));
            try
            {
                var cg = root.GetComponent<CanvasGroup>();
                var btnGo = new GameObject("BackToStartButton", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(root.transform, false);
                var img = btnGo.GetComponent<Image>();
                var btn = btnGo.GetComponent<Button>();
                btn.transition = Selectable.Transition.ColorTint;

                // Reproduce DraftOverlayPresenter.Awake() disabling CanvasGroup while Button still uses ColorTint.
                cg.interactable = false;
                img.canvasRenderer.SetColor(new Color(0.78f, 0.78f, 0.78f, 0.50f));

                var presenter = CommonBackButtonPresenter.Apply(btn, (RectTransform)root.transform);
                cg.interactable = true;
                presenter.ApplyVisualStateImmediate();

                Assert.That(img.canvasRenderer.GetColor(), Is.EqualTo(Color.white),
                    "CanvasRenderer color must be reset to pure white so Back button never stays dim in Draft.");
                Assert.That(img.color, Is.EqualTo(Color.white));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void CommonBackButtonPresenter_MirrorsGearButtonAcrossDifferentCanvasScales()
        {
            // The presenter mirrors the first GearButton in the scene; start empty so objects left by earlier tests cannot win.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ownCanvasGo = new GameObject("OwnCanvas", typeof(RectTransform), typeof(Canvas));
            var gearCanvasGo = new GameObject("GlobalSettingsMenuCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(Project333.Runtime.Presentation.Settings.GlobalSettingsMenuController));
            try
            {
                var ownCanvas = ownCanvasGo.GetComponent<Canvas>();
                ownCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                ownCanvas.scaleFactor = 1.118034f; // 2400x1080 match=0.5 (Shop / CardPackOpening)

                var gearCanvas = gearCanvasGo.GetComponent<Canvas>();
                gearCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                gearCanvas.scaleFactor = 1.0f; // 2400x1080 match=1.0 (GlobalSettingsMenuCanvas)

                var gearSafe = new GameObject("SafeAreaRoot", typeof(RectTransform));
                gearSafe.transform.SetParent(gearCanvasGo.transform, false);
                var gearBtnGo = new GameObject("GearButton", typeof(RectTransform));
                gearBtnGo.transform.SetParent(gearSafe.transform, false);
                var gearRt = (RectTransform)gearBtnGo.transform;
                gearRt.anchorMin = gearRt.anchorMax = gearRt.pivot = new Vector2(1f, 1f);
                gearRt.anchoredPosition = new Vector2(-24f, -24f);
                gearRt.sizeDelta = new Vector2(86f, 86f);

                var backBtnGo = new GameObject("BackButton", typeof(RectTransform), typeof(Image), typeof(Button));
                backBtnGo.transform.SetParent(ownCanvasGo.transform, false);
                var presenter = CommonBackButtonPresenter.Apply(backBtnGo.GetComponent<Button>(), (RectTransform)ownCanvasGo.transform);
                presenter.SyncMirrorWithGearButton();

                var backRt = (RectTransform)backBtnGo.transform;
                // Physical screen pixels = anchoredPosition/sizeDelta * canvas.scaleFactor must exactly mirror GearButton!
                Assert.That(backRt.anchoredPosition.x * ownCanvas.scaleFactor, Is.EqualTo(24f).Within(0.05f));
                Assert.That(backRt.anchoredPosition.y * ownCanvas.scaleFactor, Is.EqualTo(-24f).Within(0.05f));
                Assert.That(backRt.sizeDelta.x * ownCanvas.scaleFactor, Is.EqualTo(86f).Within(0.05f));
                Assert.That(backRt.sizeDelta.y * ownCanvas.scaleFactor, Is.EqualTo(86f).Within(0.05f));
            }
            finally
            {
                Object.DestroyImmediate(ownCanvasGo);
                Object.DestroyImmediate(gearCanvasGo);
            }
        }

        [Test]
        public void AllFiveScenes_PlaceUnifiedTopLeftBackButtonAtExactSamePositionAndSize()
        {
            AssertSceneBackButton("Assets/Draft_VSlice.unity", scene =>
            {
                var ctrl = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<DraftSceneController>(true)).Single();
                typeof(DraftSceneController).GetMethod("EnsureReturnToStartButton", HiddenInstance).Invoke(ctrl, null);
                var btn = (Button)typeof(DraftSceneController).GetField("_returnToStartButton", HiddenInstance).GetValue(ctrl);
                var title = ctrl.transform.Find("HeaderPanel/SceneTitle")?.GetComponent<Text>();
                return (btn, title);
            });

            AssertSceneBackButton("Assets/DeckBuilding_VSlice.unity", scene =>
            {
                var presenter = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<DraftOverlayPresenter>(true)).Single();
                presenter.RefreshEditableSceneUi();
                var btn = (Button)typeof(DraftOverlayPresenter).GetField("_backButton", HiddenInstance).GetValue(presenter);
                return (btn, null);
            });

            AssertSceneBackButton("Assets/Shop_VSlice.unity", scene =>
            {
                var ctrl = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ShopSceneController>(true)).Single();
                ctrl.EnsureEditableHierarchy();
                var btn = (Button)typeof(ShopSceneController).GetField("_backButton", HiddenInstance).GetValue(ctrl);
                var title = (Text)typeof(ShopSceneController).GetField("_titleText", HiddenInstance).GetValue(ctrl);
                return (btn, title);
            });

            AssertSceneBackButton("Assets/OwnedCards_VSlice.unity", scene =>
            {
                var ctrl = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<OwnedCardsSceneController>(true)).Single();
                typeof(OwnedCardsSceneController).GetMethod("AutoAssignSceneReferences", HiddenInstance).Invoke(ctrl, null);
                typeof(OwnedCardsSceneController).GetMethod("EnsureCardGridUi", HiddenInstance).Invoke(ctrl, null);
                typeof(OwnedCardsSceneController).GetMethod("ApplyCollectionGalleryLayout", HiddenInstance).Invoke(ctrl, null);
                var btn = (Button)typeof(OwnedCardsSceneController).GetField("_backButton", HiddenInstance).GetValue(ctrl);
                var title = (Text)typeof(OwnedCardsSceneController).GetField("_titleText", HiddenInstance).GetValue(ctrl);
                return (btn, title);
            });

            AssertSceneBackButton("Assets/CardPackOpening_VSlice.unity", scene =>
            {
                var ctrl = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<CardPackOpeningSceneController>(true)).Single();
                ctrl.InitializeForTest(null);
                var btn = (Button)typeof(CardPackOpeningSceneController).GetField("_backButton", HiddenInstance).GetValue(ctrl);
                var title = (Text)typeof(CardPackOpeningSceneController).GetField("_titleText", HiddenInstance).GetValue(ctrl);
                return (btn, title);
            });
        }

        private static void AssertSceneBackButton(string scenePath, System.Func<Scene, (Button Button, Text Title)> prepare)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                    {
                        if (!canvas.isRootCanvas) continue;
                        canvas.renderMode = RenderMode.WorldSpace;
                        var canvasRect = (RectTransform)canvas.transform;
                        canvasRect.localScale = Vector3.one;
                        canvasRect.sizeDelta = new Vector2(1920f, 1080f);
                        canvasRect.ForceUpdateRectTransforms();
                    }
                }

                var (btn, title) = prepare(scene);
                Canvas.ForceUpdateCanvases();

                Assert.That(btn, Is.Not.Null, scenePath + " back button missing.");
                var presenter = btn.GetComponent<CommonBackButtonPresenter>();
                Assert.That(presenter, Is.Not.Null, scenePath + " missing CommonBackButtonPresenter.");
                var rt = (RectTransform)btn.transform;
                Assert.That(rt.anchorMin, Is.EqualTo(new Vector2(0f, 1f)), scenePath);
                Assert.That(rt.anchorMax, Is.EqualTo(new Vector2(0f, 1f)), scenePath);
                Assert.That(rt.pivot, Is.EqualTo(new Vector2(0f, 1f)), scenePath);
                Assert.That(rt.anchoredPosition, Is.EqualTo(CommonBackButtonPresenter.UnifiedPosition), scenePath);
                Assert.That(rt.sizeDelta, Is.EqualTo(CommonBackButtonPresenter.UnifiedSize), scenePath);
                Assert.That(btn.GetComponent<Image>().sprite, Is.SameAs(CommonBackButtonPresenter.LoadNormalSprite()), scenePath);

                for (var i = 0; i < btn.transform.childCount; i++)
                {
                    Assert.That(btn.transform.GetChild(i).gameObject.activeSelf, Is.False,
                        scenePath + " legacy child " + btn.transform.GetChild(i).name + " must be hidden.");
                }

                if (title != null)
                {
                    var corners = new Vector3[4];
                    var canvasRect = (RectTransform)btn.GetComponentInParent<Canvas>().rootCanvas.transform;
                    Rect BoundsInCanvas(RectTransform target)
                    {
                        target.GetWorldCorners(corners);
                        var bl = canvasRect.InverseTransformPoint(corners[0]);
                        var tr = canvasRect.InverseTransformPoint(corners[2]);
                        return Rect.MinMaxRect(bl.x, bl.y, tr.x, tr.y);
                    }

                    var backBounds = BoundsInCanvas(rt);
                    var titleBounds = BoundsInCanvas(title.rectTransform);
                    Assert.That(backBounds.Overlaps(titleBounds), Is.False,
                        $"{scenePath}: BackButton {backBounds} must not overlap Title {titleBounds}.");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
