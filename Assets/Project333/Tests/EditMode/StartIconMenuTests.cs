using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Presentation.Startup;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class StartIconMenuTests
    {
        private const BindingFlags HiddenInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags HiddenStatic = BindingFlags.Static | BindingFlags.NonPublic;

        private readonly Dictionary<FieldInfo, object> _previousSession = new Dictionary<FieldInfo, object>();
        private DailyDungeonStatusResponse _previousDailyStatus;

        [SetUp]
        public void SetUp()
        {
            _previousDailyStatus = DailyDungeonSessionState.LastStatus;
        }

        [TearDown]
        public void TearDown()
        {
            DailyDungeonSessionState.ApplyStatus(_previousDailyStatus);
            foreach (var pair in _previousSession)
            {
                pair.Key.SetValue(null, pair.Value);
            }

            _previousSession.Clear();
        }

        [TestCase("StartIcon_StartGame")]
        [TestCase("StartIcon_Continue")]
        [TestCase("StartIcon_DailyGold")]
        [TestCase("StartIcon_DailyStardust")]
        [TestCase("StartIcon_DailyCardPack")]
        [TestCase("StartIcon_DailyTicket")]
        [TestCase("StartIcon_Shop")]
        [TestCase("StartIcon_CardPacks")]
        [TestCase("StartIcon_OwnedCards")]
        public void StartMenuIconPairs_LoadFromResourcesWithDistinctNormalAndPressedSprites(string baseName)
        {
            var normal = GameStartSceneController.LoadStartMenuIconSprite(baseName + "_Normal");
            var pressed = GameStartSceneController.LoadStartMenuIconSprite(baseName + "_Pressed");

            Assert.That(normal, Is.Not.Null, baseName + "_Normal missing from Resources.");
            Assert.That(pressed, Is.Not.Null, baseName + "_Pressed missing from Resources.");
            Assert.That(normal, Is.Not.SameAs(pressed));
            Assert.That(normal.texture, Is.Not.Null);
            Assert.That(pressed.texture, Is.Not.Null);
            Assert.That(normal.texture.width, Is.EqualTo(256));
            Assert.That(normal.texture.height, Is.EqualTo(256));
            Assert.That(pressed.texture.width, Is.EqualTo(256));
            Assert.That(pressed.texture.height, Is.EqualTo(256));
        }

        [Test]
        public void ActualStartScene_AppliesTwoRowIconMenuLayout_AndIsIdempotent()
        {
            var scene = EditorSceneManager.OpenScene("Assets/GameStart_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var start = scene.GetRootGameObjects()
                    .SelectMany(g => g.GetComponentsInChildren<GameStartSceneController>(true))
                    .Single();
                var materialize = typeof(GameStartSceneController).GetMethod("MaterializeMissingStartUiObjects", HiddenInstance);

                materialize.Invoke(start, null);
                var countAfterFirst = start.GetComponentsInChildren<Component>(true).Length;
                materialize.Invoke(start, null);
                var countAfterSecond = start.GetComponentsInChildren<Component>(true).Length;

                Assert.That(start.IsIconMenuApplied, Is.True);
                Assert.That(countAfterSecond, Is.EqualTo(countAfterFirst), "Second materialize must add 0 components.");

                var startBtn = GetField<Button>(start, "_startGameButton");
                var dailyBtn = start.DailyDungeonButton;
                var shopBtn = GetField<Button>(start, "_shopButton");
                var packsBtn = start.CardPacksButton;
                var ownedBtn = GetField<Button>(start, "_ownedCardsButton");

                var allButtons = new[] { startBtn, dailyBtn, shopBtn, packsBtn, ownedBtn };
                foreach (var btn in allButtons)
                {
                    Assert.That(btn, Is.Not.Null);
                    var anim = btn.GetComponent<StartIconButtonAnimator>();
                    Assert.That(anim, Is.Not.Null, btn.name + " needs StartIconButtonAnimator.");
                    Assert.That(anim.NormalSprite, Is.Not.Null, btn.name + " normal sprite missing.");
                    Assert.That(anim.PressedSprite, Is.Not.Null, btn.name + " pressed sprite missing.");
                    Assert.That(anim.IconImage, Is.Not.Null);
                    Assert.That(anim.IconImage.sprite, Is.SameAs(anim.NormalSprite));
                    Assert.That(btn.GetComponent<Image>().type, Is.EqualTo(Image.Type.Sliced), "Rounded 9-slice plate expected.");
                }

                // All 5 remain direct children of MainButtonStack so sibling invariants stay intact.
                var parent = startBtn.transform.parent;
                Assert.That(allButtons.All(b => b.transform.parent == parent), Is.True);
                var vlg = parent.GetComponent<VerticalLayoutGroup>();
                Assert.That(vlg == null || !vlg.enabled, Is.True, "VerticalLayoutGroup must be disabled for 2-row grid.");

                var startRect = (RectTransform)startBtn.transform;
                var dailyRect = (RectTransform)dailyBtn.transform;
                var shopRect = (RectTransform)shopBtn.transform;
                var packsRect = (RectTransform)packsBtn.transform;
                var ownedRect = (RectTransform)ownedBtn.transform;

                // Top row: Start Game (left) & Daily Dungeon (right), symmetric & higher than bottom row.
                Assert.That(startRect.anchoredPosition.y, Is.EqualTo(dailyRect.anchoredPosition.y).Within(0.01f));
                Assert.That(startRect.anchoredPosition.x, Is.LessThan(0f));
                Assert.That(dailyRect.anchoredPosition.x, Is.GreaterThan(0f));
                Assert.That(startRect.anchoredPosition.x + dailyRect.anchoredPosition.x, Is.EqualTo(0f).Within(0.01f));

                // Bottom row: Shop (left), Card Packs (center), Owned Cards (right), symmetric.
                Assert.That(shopRect.anchoredPosition.y, Is.EqualTo(packsRect.anchoredPosition.y).Within(0.01f));
                Assert.That(packsRect.anchoredPosition.y, Is.EqualTo(ownedRect.anchoredPosition.y).Within(0.01f));
                Assert.That(startRect.anchoredPosition.y, Is.GreaterThan(shopRect.anchoredPosition.y + 150f));
                Assert.That(shopRect.anchoredPosition.x, Is.LessThan(packsRect.anchoredPosition.x));
                Assert.That(packsRect.anchoredPosition.x, Is.EqualTo(0f).Within(0.01f));
                Assert.That(ownedRect.anchoredPosition.x, Is.GreaterThan(packsRect.anchoredPosition.x));
                Assert.That(shopRect.anchoredPosition.x + ownedRect.anchoredPosition.x, Is.EqualTo(0f).Within(0.01f));

                // Verify none of the 5 icon buttons overlap each other.
                var rects = allButtons.Select(b =>
                {
                    var rt = (RectTransform)b.transform;
                    return new Rect(
                        rt.anchoredPosition.x - rt.sizeDelta.x * 0.5f,
                        rt.anchoredPosition.y - rt.sizeDelta.y * 0.5f,
                        rt.sizeDelta.x,
                        rt.sizeDelta.y);
                }).ToArray();
                for (var i = 0; i < rects.Length; i++)
                {
                    for (var j = i + 1; j < rects.Length; j++)
                    {
                        Assert.That(rects[i].Overlaps(rects[j]), Is.False,
                            allButtons[i].name + " overlaps " + allButtons[j].name);
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void DailyDungeonIcon_SwitchesDynamicallyAcrossAllFourRewardTypes_AndFallbackSchedule()
        {
            // Verify KST day-of-week fallback schedule matches docs/daily_dungeon.md.
            // 2026-12-14 is Monday (UTC 03:00 -> KST 12:00 Monday).
            Assert.That(GameStartSceneController.ResolveFallbackDailyDungeonRewardKind(new DateTimeOffset(2026, 12, 14, 3, 0, 0, TimeSpan.Zero)), Is.EqualTo(DailyDungeonClient.RewardGold));
            Assert.That(GameStartSceneController.ResolveFallbackDailyDungeonRewardKind(new DateTimeOffset(2026, 12, 15, 3, 0, 0, TimeSpan.Zero)), Is.EqualTo(DailyDungeonClient.RewardCardPack));
            Assert.That(GameStartSceneController.ResolveFallbackDailyDungeonRewardKind(new DateTimeOffset(2026, 12, 16, 3, 0, 0, TimeSpan.Zero)), Is.EqualTo(DailyDungeonClient.RewardStardust));
            Assert.That(GameStartSceneController.ResolveFallbackDailyDungeonRewardKind(new DateTimeOffset(2026, 12, 17, 3, 0, 0, TimeSpan.Zero)), Is.EqualTo(DailyDungeonClient.RewardGold));
            Assert.That(GameStartSceneController.ResolveFallbackDailyDungeonRewardKind(new DateTimeOffset(2026, 12, 18, 3, 0, 0, TimeSpan.Zero)), Is.EqualTo(DailyDungeonClient.RewardCardPack));
            Assert.That(GameStartSceneController.ResolveFallbackDailyDungeonRewardKind(new DateTimeOffset(2026, 12, 19, 3, 0, 0, TimeSpan.Zero)), Is.EqualTo(DailyDungeonClient.RewardStardust));
            Assert.That(GameStartSceneController.ResolveFallbackDailyDungeonRewardKind(new DateTimeOffset(2026, 12, 20, 3, 0, 0, TimeSpan.Zero)), Is.EqualTo(DailyDungeonClient.RewardTickets));

            var scene = EditorSceneManager.OpenScene("Assets/GameStart_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var start = scene.GetRootGameObjects()
                    .SelectMany(g => g.GetComponentsInChildren<GameStartSceneController>(true))
                    .Single();
                SetSession("AccountId", "daily-icon-test-account");
                SetSession("SessionToken", "daily-icon-test-token");
                typeof(GameStartSceneController).GetMethod("MaterializeMissingStartUiObjects", HiddenInstance).Invoke(start, null);

                var dailyAnim = start.DailyDungeonButton.GetComponent<StartIconButtonAnimator>();
                var kinds = new[]
                {
                    (DailyDungeonClient.RewardGold, "StartIcon_DailyGold"),
                    (DailyDungeonClient.RewardStardust, "StartIcon_DailyStardust"),
                    (DailyDungeonClient.RewardCardPack, "StartIcon_DailyCardPack"),
                    (DailyDungeonClient.RewardTickets, "StartIcon_DailyTicket")
                };

                foreach (var (rewardKind, expectedBase) in kinds)
                {
                    DailyDungeonSessionState.EnsureAccountScope("daily-icon-test-account");
                    DailyDungeonSessionState.ApplyStatus(new DailyDungeonStatusResponse
                    {
                        RewardKind = rewardKind,
                        AttemptLimit = 3,
                        RemainingAttempts = 2
                    });
                    start.RefreshUiFromExternalState();

                    Assert.That(start.AppliedDailyDungeonIconKind, Is.EqualTo(rewardKind));
                    Assert.That(dailyAnim.NormalSprite.name, Is.EqualTo(expectedBase + "_Normal"));
                    Assert.That(dailyAnim.PressedSprite.name, Is.EqualTo(expectedBase + "_Pressed"));
                    Assert.That(dailyAnim.IconImage.sprite, Is.SameAs(dailyAnim.NormalSprite));
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void StartIconButtonAnimator_SwapsToPressedSpriteOnPointerDown_AndIgnoresWhenDisabled()
        {
            var go = new GameObject("TestIconBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            try
            {
                var button = go.GetComponent<Button>();
                var plate = go.GetComponent<Image>();
                var artGo = new GameObject("Art", typeof(RectTransform), typeof(Image));
                artGo.transform.SetParent(go.transform, false);
                var art = artGo.GetComponent<Image>();
                var glowGo = new GameObject("Glow", typeof(RectTransform), typeof(Image));
                glowGo.transform.SetParent(go.transform, false);
                var glow = glowGo.GetComponent<Image>();

                var normal = GameStartSceneController.LoadStartMenuIconSprite("StartIcon_CardPacks_Normal");
                var pressed = GameStartSceneController.LoadStartMenuIconSprite("StartIcon_CardPacks_Pressed");
                var animator = go.AddComponent<StartIconButtonAnimator>();
                art.rectTransform.anchoredPosition = new Vector2(0f, 26f);
                animator.Configure(button, art, glow, plate, normal, pressed, Color.yellow, 0f, -10f);

                Assert.That(art.sprite, Is.SameAs(normal));
                Assert.That(animator.IsPressedVisualActive, Is.False);
                Assert.That(art.rectTransform.anchoredPosition.y, Is.EqualTo(26f).Within(0.01f));

                var pointer = new PointerEventData(null);
                animator.OnPointerDown(pointer);
                Assert.That(animator.IsPressedVisualActive, Is.True);
                Assert.That(art.sprite, Is.SameAs(pressed), "Pressing CardPacks icon must swap to opening-glow sprite.");
                Assert.That(art.rectTransform.anchoredPosition.y, Is.EqualTo(16f).Within(0.01f),
                    "Pressed extra Y offset (-10) must apply immediately on pointer down.");

                animator.OnPointerUp(pointer);
                Assert.That(animator.IsPressedVisualActive, Is.False);
                Assert.That(art.sprite, Is.SameAs(normal));
                Assert.That(art.rectTransform.anchoredPosition.y, Is.EqualTo(26f).Within(0.01f));

                button.interactable = false;
                animator.ApplyVisualStateImmediate();
                animator.OnPointerDown(pointer);
                Assert.That(animator.IsPressedVisualActive, Is.False);
                Assert.That(art.sprite, Is.SameAs(normal), "Disabled button must not enter pressed state.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static T GetField<T>(object target, string name) =>
            (T)target.GetType().GetField(name, HiddenInstance).GetValue(target);

        private void SetSession(string property, object value)
        {
            var field = typeof(AccountSessionState).GetField("<" + property + ">k__BackingField", HiddenStatic);
            Assert.IsNotNull(field, property);
            if (!_previousSession.ContainsKey(field))
            {
                _previousSession[field] = field.GetValue(null);
            }

            field.SetValue(null, value);
        }
    }
}
