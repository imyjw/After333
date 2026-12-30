using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Startup;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // CC-20261208-08 / CC-20261209-01: Google-only login gate, server notice, background ambience.
    public sealed class GameStartExtraImprovementTests
    {
        private const BindingFlags HiddenStatic = BindingFlags.Static | BindingFlags.NonPublic;
        private readonly Dictionary<string, string> _preferences = new Dictionary<string, string>();
        private readonly List<Object> _created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            foreach (var key in new[] { StartNoticeCache.MessagePlayerPrefsKey, StartNoticeCache.EndsAtPlayerPrefsKey })
            {
                _preferences[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
                PlayerPrefs.DeleteKey(key);
            }

            ResetDismissedNotice();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _created) if (item != null) Object.DestroyImmediate(item);
            _created.Clear();
            foreach (var item in _preferences)
                if (item.Value == null) PlayerPrefs.DeleteKey(item.Key); else PlayerPrefs.SetString(item.Key, item.Value);
            _preferences.Clear();
            PlayerPrefs.Save();
            ResetDismissedNotice();
        }

        [Test]
        public void LoginGate_IsGoogleOnly_AndRemovesOldGameIdControls()
        {
            // 2026-12-09: app sign-in is Google only. An older saved gate still has the Game ID form.
            var go = Track(new GameObject("AccountLoginGateCanvas", typeof(RectTransform)));
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(go.transform, false);
            ((RectTransform)panel.transform).sizeDelta = new Vector2(760f, 660f);
            foreach (var name in new[] { "GameIdInput", "PasswordInput", "DisplayNameInput", "LoginButton", "RegisterButton" })
                new GameObject(name, typeof(RectTransform)).transform.SetParent(panel.transform, false);

            var gate = go.AddComponent<AccountLoginGateView>();
            gate.EnsureEditableHierarchy();
            foreach (var name in new[] { "GameIdInput", "PasswordInput", "DisplayNameInput", "LoginButton", "RegisterButton" })
                Assert.That(panel.transform.Find(name), Is.Null, name + " must be removed.");
            Assert.That(go.GetComponentsInChildren<InputField>(true), Is.Empty);
            var google = panel.transform.Find("GoogleButton").GetComponent<Button>();
            Assert.That(((RectTransform)panel.transform).sizeDelta, Is.EqualTo(new Vector2(860f, 430f)), "Consent layout applied once.");

            gate.SetState(false, null, true);
            Assert.That(Field<Text>(gate, "_statusText").text, Is.EqualTo(AccountLoginGateView.DefaultStatus));
            Assert.That(Field<Text>(gate, "_googleButtonLabel").text, Is.EqualTo(AccountLoginGateView.GoogleButtonText));
            Assert.That(google.interactable, Is.True);

            ((RectTransform)panel.transform).sizeDelta = new Vector2(800f, 400f);
            gate.EnsureEditableHierarchy();
            Assert.That(((RectTransform)panel.transform).sizeDelta, Is.EqualTo(new Vector2(800f, 400f)), "Later Inspector edits are kept.");
            var expired = (string)typeof(GameStartSceneController).GetMethod("BuildExpiredLoginStatus", HiddenStatic).Invoke(null, null);
            Assert.That(expired, Does.Contain("Google").And.Not.Contain("Game ID"));
        }

        [Test]
        public void ServerNotice_ParsesFromStatus_CachesUntilExpiry()
        {
            var withNotice = JsonUtility.FromJson<ServerStatusResponse>(
                "{\"Status\":\"Ok\",\"Notice\":{\"Message\":\"12월 10일 02:00~04:00 점검\",\"EndsAtUtc\":\"2099-01-01T00:00:00Z\"}}");
            Assert.That(withNotice.ResolvedNotice.ResolvedMessage, Is.EqualTo("12월 10일 02:00~04:00 점검"));
            Assert.That(JsonUtility.FromJson<ServerStatusResponse>("{\"Status\":\"Ok\",\"Notice\":null}").ResolvedNotice, Is.Null);
            Assert.That(JsonUtility.FromJson<ServerStatusResponse>("{\"Status\":\"Ok\"}").ResolvedNotice, Is.Null);

            StartNoticeCache.Apply(withNotice.ResolvedNotice);
            Assert.That(StartNoticeCache.TryGetActive(DateTimeOffset.UtcNow, out var message), Is.True);
            Assert.That(message, Is.EqualTo("12월 10일 02:00~04:00 점검"));
            Assert.That(StartNoticeCache.TryGetActive(new DateTimeOffset(2099, 1, 2, 0, 0, 0, TimeSpan.Zero), out _), Is.False,
                "An expired notice is not shown even if the server never cleared it.");

            StartNoticeCache.Apply(null);
            Assert.That(StartNoticeCache.TryGetActive(DateTimeOffset.UtcNow, out _), Is.False);
        }

        [Test]
        public void NoticeBanner_ShowsDismissesAndReturnsForANewMessage()
        {
            var host = Track(new GameObject("BannerHost", typeof(RectTransform)));
            var banner = StartNoticeBanner.EnsureUnder(host.transform);
            Assert.That(banner.GetComponent<Canvas>().sortingOrder, Is.GreaterThan(AccountLoginGateView.SortingOrder));

            banner.Show("점검 안내");
            Assert.That(banner.IsShowing, Is.True);
            Assert.That(banner.Label, Is.EqualTo("공지 · 점검 안내"));
            banner.Dismiss();
            Assert.That(banner.IsShowing, Is.False);
            banner.Show("점검 안내");
            Assert.That(banner.IsShowing, Is.False, "A dismissed message stays hidden for this run.");
            banner.Show("새 공지");
            Assert.That(banner.IsShowing, Is.True);
            var message = new string('가', 96) + "\n" + new string('나', 103);
            banner.Show(message);
            var label = banner.transform.Find("Panel/Label").GetComponent<Text>();
            Assert.That(label.text, Is.EqualTo("공지 · " + message));
            Assert.That(label.resizeTextForBestFit, Is.False);
            Assert.That(label.rectTransform.rect.height, Is.GreaterThanOrEqualTo(label.preferredHeight));
            banner.Show(string.Empty);
            Assert.That(banner.IsShowing, Is.False);
        }

        [Test]
        public void BackgroundAmbience_UsesOpaquePixelsInsideTheCoverCrop()
        {
            var texture = Track(new Texture2D(2752, 1536));
            var sprite = Track(Sprite.Create(texture, new Rect(0f, 0f, 2752f, 1536f), new Vector2(0.5f, 0.5f), 100f));
            var go = Track(new GameObject("Background", typeof(RectTransform), typeof(Image)));
            ((RectTransform)go.transform).sizeDelta = new Vector2(2400f, 1080f);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;

            var ambience = StartBackgroundAmbience.Attach(image);
            Assert.That(ambience.MoteCount, Is.EqualTo(13), "Fireflies only: 7 in the left forest, 6 in the right garden.");
            Assert.That(StartBackgroundAmbience.Attach(image).MoteCount, Is.EqualTo(13), "Attaching twice does not duplicate motes.");
            foreach (var mote in go.GetComponentsInChildren<Image>(true))
            {
                if (mote == image) continue;
                Assert.That(mote.color.a, Is.EqualTo(1f), "Pixel style: no translucent glow.");
                Assert.That(mote.raycastTarget, Is.False);
            }

            var rect = new Rect(-1200f, -540f, 2400f, 1080f);
            var spriteSize = new Vector2(2752f, 1536f);
            Assert.That(StartBackgroundAmbience.TryMapImagePoint(rect, spriteSize, new Vector2(0.5f, 0.5f), out var center), Is.True);
            Assert.That(center.x, Is.EqualTo(0f).Within(0.01f));
            var shown = (2752f / 1536f) / (2400f / 1080f); // visible fraction of the art's height
            Assert.That(center.y, Is.EqualTo(-540f + (0.5f - (1f - shown)) / shown * 1080f).Within(0.01f));
            Assert.That(StartBackgroundAmbience.TryMapImagePoint(rect, spriteSize, new Vector2(0.5f, 0.01f), out var top), Is.True,
                "The top of the art is never cropped.");
            Assert.That(top.y, Is.EqualTo(-540f + (0.99f - (1f - shown)) / shown * 1080f).Within(0.01f));
            Assert.That(StartBackgroundAmbience.TryMapImagePoint(rect, spriteSize, new Vector2(0.5f, 0.95f), out _), Is.False,
                "On a 20:9 screen only the bottom strip is cut.");
        }

        private T Track<T>(T item) where T : Object
        {
            _created.Add(item);
            return item;
        }

        private static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        private static void ResetDismissedNotice() =>
            typeof(StartNoticeBanner).GetField("_dismissedMessage", HiddenStatic).SetValue(null, string.Empty);
    }
}
