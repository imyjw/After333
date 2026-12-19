using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Startup;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // 2026-12-18 (CC-20261218-13): the title logo is a separate image over a logo-free background.
    public sealed class StartTitleLogoTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
        }

        [Test]
        public void LogoAndLogoFreeBackground_AreAvailableAsSprites()
        {
            var logo = Resources.Load<Sprite>(StartTitleLogo.DefaultResourcePath);
            Assert.That(logo, Is.Not.Null, "GameStartLogo must import as a sprite.");
            Assert.That(logo.rect.width, Is.GreaterThan(logo.rect.height), "The logo is a wide emblem.");
            Assert.That(Resources.Load<Sprite>("Project333/StartScene/GG"), Is.Not.Null);
        }

        [TestCase(1920f, 1080f)]
        [TestCase(2340f, 1080f)]
        [TestCase(1280f, 720f)]
        public void Logo_UsesScreenHeightUnits_OnEveryAspectRatio(float width, float height)
        {
            var logo = Resources.Load<Sprite>(StartTitleLogo.DefaultResourcePath);
            var background = CreateBackground(width, height);

            var title = StartTitleLogo.Attach(background, logo, StartTitleLogo.DefaultCenterFromTop, StartTitleLogo.DefaultHeight);

            var rect = title.LogoRect;
            Assert.That(rect.parent, Is.SameAs(background.transform), "The logo sits on the background, behind all UI.");
            Assert.That(rect.sizeDelta.y, Is.EqualTo(height * StartTitleLogo.DefaultHeight).Within(0.01f));
            Assert.That(rect.sizeDelta.x / rect.sizeDelta.y, Is.EqualTo(logo.rect.width / logo.rect.height).Within(0.001f));
            Assert.That(rect.anchoredPosition.y, Is.EqualTo(-height * StartTitleLogo.DefaultCenterFromTop).Within(0.01f));
            Assert.That(rect.anchoredPosition.x, Is.EqualTo(0f).Within(0.01f));
            Assert.That(title.LogoImage.raycastTarget, Is.False, "The logo must not block the menu.");
            // Bottom edge stays above the login panel / start menu band (about 46% of the height).
            Assert.That(height * StartTitleLogo.DefaultCenterFromTop + rect.sizeDelta.y * 0.5f, Is.LessThan(height * 0.46f));
        }

        [Test]
        public void Attach_IsIdempotent()
        {
            var logo = Resources.Load<Sprite>(StartTitleLogo.DefaultResourcePath);
            var background = CreateBackground(1920f, 1080f);
            StartTitleLogo.Attach(background, logo, 0.2f, 0.3f);
            StartTitleLogo.Attach(background, logo, 0.25f, 0.36f);
            var count = 0;
            foreach (Transform child in background.transform)
            {
                if (child.name == StartTitleLogo.ObjectName) count++;
            }

            Assert.That(count, Is.EqualTo(1));
            Assert.That(background.GetComponents<StartTitleLogo>().Length, Is.EqualTo(1));
        }

        // The real start scene: the logo bottom stays above the login panel and the icon menu.
        // Set AFTER333_LOGIN_CAPTURE_DIR to also save logo-*.png screenshots.
        [TestCase(1920, 1080)]
        [TestCase(2340, 1080)]
        [TestCase(2560, 1080)]
        [TestCase(2400, 1080)]
        [TestCase(1440, 1080)]
        // The scene CanvasScaler matches a 1080-unit height, so smaller screens (1280x720 ...) lay out like these.
        public void ActualStartScene_LogoSitsAboveLoginPanelAndMenu(int width, int height)
        {
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            var scene = EditorSceneManager.OpenScene("Assets/GameStart_VSlice.unity", OpenSceneMode.Additive);
            var cameraObject = new GameObject("LogoViewportCamera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.transform.position = new Vector3(0, 0, -1000); camera.orthographic = true; camera.orthographicSize = height / 2f;
            camera.nearClipPlane = .1f; camera.farClipPlane = 2000;
            var target = new RenderTexture(width, height, 24); target.Create(); camera.targetTexture = target;
            try
            {
                var scripts = scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
                foreach (var script in scripts) if (script != null && script.GetType().Assembly == typeof(StartTitleLogo).Assembly) script.enabled = false;
                foreach (var cam in scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Camera>(true))) cam.enabled = false;
                var start = scripts.OfType<GameStartSceneController>().Single();
                var login = scripts.OfType<AccountLoginGateView>().Single();
                login.EnsureEditableHierarchy(); login.SetVisible(true);
                foreach (var canvas in scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Canvas>(true)).Where(x => x.isRootCanvas))
                {
                    var scaler = canvas.GetComponent<CanvasScaler>(); if (scaler != null) scaler.enabled = false;
                    canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 100;
                    var rect = (RectTransform)canvas.transform; rect.localScale = Vector3.one; rect.sizeDelta = new Vector2(width, height); rect.anchoredPosition3D = Vector3.zero;
                }
                typeof(GameStartSceneController).GetMethod("EnsureTitleLogo", hidden).Invoke(start, null);
                Canvas.ForceUpdateCanvases();
                typeof(AccountLoginGateView).GetMethod("LateUpdate", hidden)?.Invoke(login, null);
                var background = (Image)typeof(GameStartSceneController).GetField("_backgroundImage", hidden).GetValue(start);
                var title = background.GetComponent<StartTitleLogo>();
                Assert.That(title, Is.Not.Null, "The start scene must add the title logo.");
                title.Layout(); Canvas.ForceUpdateCanvases();
                float Bottom(RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); return RectTransformUtility.WorldToScreenPoint(camera, c[0]).y; }
                float Top(RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); return RectTransformUtility.WorldToScreenPoint(camera, c[1]).y; }
                var logoBottom = Bottom(title.LogoRect);
                Assert.That(Top(title.LogoRect), Is.LessThanOrEqualTo(height + 0.5f), "Logo must stay on screen.");
                var panel = (RectTransform)typeof(AccountLoginGateView).GetField("_panel", hidden).GetValue(login);
                Assert.That(logoBottom, Is.GreaterThan(Top(panel)), "Logo must not overlap the login panel.");
                var startButton = (Button)typeof(GameStartSceneController).GetField("_startGameButton", hidden).GetValue(start);
                Assert.That(logoBottom, Is.GreaterThan(Top((RectTransform)startButton.transform)), "Logo must not overlap the icon menu.");

                var directory = Environment.GetEnvironmentVariable("AFTER333_LOGIN_CAPTURE_DIR");
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                    foreach (var state in new[] { "login", "menu" })
                    {
                        login.SetVisible(state == "login"); Canvas.ForceUpdateCanvases(); camera.Render();
                        var old = RenderTexture.active; RenderTexture.active = target;
                        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
                        try { image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply(); File.WriteAllBytes(Path.Combine(directory, "logo-" + state + "-" + width + "x" + height + ".png"), image.EncodeToPNG()); }
                        finally { RenderTexture.active = old; Object.DestroyImmediate(image); }
                    }
                }
            }
            finally { Object.DestroyImmediate(cameraObject); Object.DestroyImmediate(target); EditorSceneManager.CloseScene(scene, true); }
        }

        private Image CreateBackground(float width, float height)
        {
            _root = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            var go = new GameObject("Background", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(_root.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            var image = go.GetComponent<Image>();
            image.sprite = Resources.Load<Sprite>("Project333/StartScene/GG");
            return image;
        }
    }
}
