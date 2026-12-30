using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Application.Tutorial;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation;
using Project333.Runtime.Presentation.Draft;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.PackOpening;
using Project333.Runtime.Presentation.Shop;
using Project333.Runtime.Presentation.Startup;
using Project333.Runtime.Presentation.Tutorial;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class CardPackOpeningSceneTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (var i = _created.Count - 1; i >= 0; i--)
                if (_created[i] != null) UnityEngine.Object.DestroyImmediate(_created[i]);
            _created.Clear();
            TutorialRuntimeIsolation.CancelEntry();
        }

        [Test]
        public void AllSixDedicatedPackAtlasesAndEightOpeningSfxLoadFromResources()
        {
            Assert.That(CardPackVisualCatalog.AllSpecs.Count, Is.EqualTo(6));
            var textures = new HashSet<Texture2D>();
            foreach (var spec in CardPackVisualCatalog.AllSpecs)
            {
                var sprites = CardPackVisualCatalog.LoadSprites(spec.PackId);
                Assert.That(sprites.Closed, Is.Not.Null, spec.PackId + " Closed");
                Assert.That(sprites.Open, Is.Not.Null, spec.PackId + " Open");
                Assert.That(sprites.TornTop, Is.Not.Null, spec.PackId + " TornTop");
                Assert.That(textures.Add(sprites.Closed.texture), Is.True, spec.PackId + " must use its own dedicated pack texture.");
            }

            var sfxNames = new[]
            {
                "PackSelect", "PackTearTick", "PackBurst",
                "CardFlipNormal", "CardFlipRare", "CardFlipUnique", "CardFlipLegendary",
                "SurplusGoldConvert"
            };
            foreach (var sfx in sfxNames)
            {
                var clip = Resources.Load<AudioClip>("Project333/Audio/CardPack/" + sfx);
                Assert.That(clip, Is.Not.Null, "Missing card pack SFX clip: " + sfx);
                Assert.That(clip.length, Is.GreaterThan(0.03f), sfx);
            }
        }

        [Test]
        public void TearAltar_EarlyReleaseCancelsSafely_AndFullTearCommitsOnceAndRevealsCards()
        {
            var host = new GameObject("TearAltarTest", typeof(RectTransform), typeof(Canvas));
            _created.Add(host);
            ((RectTransform)host.transform).sizeDelta = new Vector2(1280f, 800f);

            var altar = CardPackTearAltarView.Create((RectTransform)host.transform, null);
            var tornPacks = new List<string>();
            var surplusGold = 0L;
            var allRevealedCount = 0;
            altar.TearCompleted += id => tornPacks.Add(id);
            altar.SurplusGoldRevealed += g => surplusGold += g;
            altar.AllCardsRevealed += () => allRevealedCount++;

            altar.StagePack(CardPackVisualCatalog.LegendaryPackId, playSound: false);
            Assert.That(altar.Phase, Is.EqualTo(CardPackAltarPhase.Staged));
            Assert.That(altar.StagedPackId, Is.EqualTo(CardPackVisualCatalog.LegendaryPackId));

            // Early release halfway across tear line must NOT commit a server draw.
            altar.SimulateTearProgress(0.55f, release: true);
            Assert.That(tornPacks, Is.Empty);
            Assert.That(altar.Phase, Is.EqualTo(CardPackAltarPhase.Staged));

            // Dragging past threshold commits exactly once.
            altar.SimulateTearProgress(0.95f, release: true);
            Assert.That(tornPacks, Is.EqualTo(new[] { CardPackVisualCatalog.LegendaryPackId }));
            Assert.That(altar.Phase, Is.EqualTo(CardPackAltarPhase.Committing));

            // Present 5 cards (1 surplus Legendary converted to +10 gold) and complete reveal.
            var items = new[]
            {
                new CardPackOpenedDisplayItem("RedDragon", "레드 드래곤", CardRarity.Legendary, null, false, 43, true, 10),
                new CardPackOpenedDisplayItem("BlueDragon", "블루 드래곤", CardRarity.Legendary, null, true, 0, false, 0),
                new CardPackOpenedDisplayItem("Nuclear", "핵미사일", CardRarity.Legendary, null, false, 1, false, 0),
                new CardPackOpenedDisplayItem("RedDragon", "레드 드래곤", CardRarity.Legendary, null, false, 43, true, 10),
                new CardPackOpenedDisplayItem("BlueDragon", "블루 드래곤", CardRarity.Legendary, null, false, 1, false, 0),
            };
            altar.PresentSinglePackResults(items);
            Assert.That(altar.Phase, Is.EqualTo(CardPackAltarPhase.Bursting));

            altar.CompleteRevealImmediatelyForTests();
            Assert.That(altar.Phase, Is.EqualTo(CardPackAltarPhase.Revealing));
            Assert.That(altar.IsAllFlipped, Is.True);
            Assert.That(surplusGold, Is.EqualTo(20L));
            Assert.That(allRevealedCount, Is.EqualTo(1));

            // Mass open summary groups by CardId and sorts highest rarity first.
            altar.PresentBatchResults(CardPackVisualCatalog.GeneralPackId, 2, new[]
            {
                new CardPackOpenedDisplayItem("Goblin", "고블린", CardRarity.Common, null, false, 1, false, 0),
                new CardPackOpenedDisplayItem("RedDragon", "레드 드래곤", CardRarity.Legendary, null, true, 0, false, 0),
                new CardPackOpenedDisplayItem("Goblin", "고블린", CardRarity.Common, null, false, 2, false, 0),
            }, totalSurplusGold: 10, totalSurplusCopies: 1);
            Assert.That(altar.Phase, Is.EqualTo(CardPackAltarPhase.BatchSummary));
        }

        [Test]
        public void OpeningController_ShelfShowsOnlyOwnedKinds_TogglesMassOpen_AndOpensAuthoritatively()
        {
            var host = new GameObject("PackOpeningControllerTest");
            _created.Add(host);
            var controller = host.AddComponent<CardPackOpeningSceneController>();
            var openCalls = new List<(string PackId, int Count)>();

            controller.InitializeForTest(
                new Dictionary<string, int>
                {
                    { CardPackVisualCatalog.GeneralPackId, 1 },
                    { CardPackVisualCatalog.RarePackId, 0 },
                    { CardPackVisualCatalog.LegendaryPackId, 3 },
                },
                (packId, count, _) =>
                {
                    openCalls.Add((packId, count));
                    return Task.FromResult(new OpenCardPackResponse
                    {
                        RequestId = Guid.NewGuid().ToString("D"),
                        PackId = packId,
                        OpenedCount = count,
                        CardIds = new[] { "Goblin", "Goblin", "SkeletonArcher", "ManaPond", "RedDragon" },
                        Packs = new[]
                        {
                            new OpenedPackBatchEntryDto
                            {
                                PackId = packId,
                                Cards = new[]
                                {
                                    new OpenedCardResultDto { CardId = "Goblin", IsNew = false, CopyCountBefore = 2 },
                                    new OpenedCardResultDto { CardId = "Goblin", IsNew = false, CopyCountBefore = 3 },
                                    new OpenedCardResultDto { CardId = "SkeletonArcher", IsNew = true, CopyCountBefore = 0 },
                                    new OpenedCardResultDto { CardId = "ManaPond", IsNew = false, CopyCountBefore = 1 },
                                    new OpenedCardResultDto { CardId = "RedDragon", IsNew = true, CopyCountBefore = 0 },
                                }
                            }
                        },
                        PackInventory = new[]
                        {
                            new PackInventoryItemDto { PackId = CardPackVisualCatalog.LegendaryPackId, Quantity = 3 }
                        }
                    });
                });

            // Only 2 owned kinds should appear on shelf (Rare with 0 is excluded!).
            Assert.That(controller.OwnedPackKindCount, Is.EqualTo(2));
            Assert.That(controller.StagedPackId, Is.EqualTo(CardPackVisualCatalog.GeneralPackId));
            // 2xN vertically scrollable grid, image-only cells (no PackName text), rounded 9-Slice sprites, and compact 'XN' pill badges.
            var shelfScroll = controller.GetComponentInChildren<ScrollRect>(true);
            Assert.That(shelfScroll, Is.Not.Null);
            Assert.That(shelfScroll.vertical, Is.True);
            Assert.That(shelfScroll.horizontal, Is.False);
            var shelfGrid = controller.GetComponentInChildren<GridLayoutGroup>(true);
            Assert.That(shelfGrid, Is.Not.Null);
            Assert.That(shelfGrid.constraintCount, Is.EqualTo(2));
            var shelfCells = controller.GetComponentsInChildren<Image>(true)
                .Where(img => img.name.StartsWith("ShelfPack_", StringComparison.Ordinal))
                .ToArray();
            Assert.That(shelfCells.Length, Is.EqualTo(2));
            foreach (var cell in shelfCells)
            {
                Assert.That(cell.type, Is.EqualTo(Image.Type.Sliced), cell.name + " must use 9-Slice rounded rect.");
                Assert.That(cell.sprite, Is.Not.Null, cell.name + " must have rounded sprite.");
                Assert.That(cell.transform.Find("PackName"), Is.Null, "Shelf cell must show pack art only without PackName text.");
                var packArt = cell.transform.Find("PackArt") as RectTransform;
                var badge = cell.transform.Find("CountBadge") as RectTransform;
                Assert.That(packArt, Is.Not.Null);
                Assert.That(badge, Is.Not.Null);
                Assert.That((packArt.anchorMin.x + packArt.anchorMax.x) * 0.5f, Is.EqualTo(0.5f).Within(0.01f), "PackArt must remain centered.");
                Assert.That(badge.anchorMax.x, Is.GreaterThan(.95f));
                Assert.That(badge.anchorMax.x - badge.anchorMin.x, Is.InRange(.30f, .55f));
                Assert.That(badge.GetComponent<Image>().type, Is.EqualTo(Image.Type.Sliced));
                Assert.That(badge.GetComponentInChildren<Text>(true).text, Does.StartWith("×"));
            }
            // General pack has qty 1 -> Mass Open button must be hidden.
            Assert.That(controller.IsMassOpenButtonVisible, Is.False);

            // Selecting Legendary pack (qty 3) stages it and enables "이 종류 모두 열기 (3개)".
            controller.SelectPackFromShelf(CardPackVisualCatalog.LegendaryPackId);
            Assert.That(controller.StagedPackId, Is.EqualTo(CardPackVisualCatalog.LegendaryPackId));
            Assert.That(controller.IsMassOpenButtonVisible, Is.True);

            // Switch back to General pack (qty 1) and tear open.
            controller.SelectPackFromShelf(CardPackVisualCatalog.GeneralPackId);
            controller.AltarView.SimulateTearProgress(0.95f, release: true);
            Assert.That(openCalls.Count, Is.EqualTo(1));
            Assert.That(openCalls[0], Is.EqualTo((CardPackVisualCatalog.GeneralPackId, 1)));
            // General pack is now depleted -> shelf has only Legendary remaining.
            Assert.That(controller.OwnedPackKindCount, Is.EqualTo(1));

            controller.AltarView.CompleteRevealImmediatelyForTests();
            Assert.That(controller.IsConfirmButtonVisible, Is.True);
            controller.OnConfirmRevealClicked();
            // Auto-stages remaining Legendary pack!
            Assert.That(controller.StagedPackId, Is.EqualTo(CardPackVisualCatalog.LegendaryPackId));
            Assert.That(controller.AltarView.Phase, Is.EqualTo(CardPackAltarPhase.Staged));

            // Empty inventory shows empty state.
            controller.InitializeForTest(new Dictionary<string, int>());
            Assert.That(controller.OwnedPackKindCount, Is.EqualTo(0));
            Assert.That(controller.AltarView.Phase, Is.EqualTo(CardPackAltarPhase.Empty));
        }

        [Test]
        public void OpeningController_RefreshAndModalBlockTears_ConfirmOnceAndRestagePreferredPack()
        {
            var host = new GameObject("BatchOpeningTest");
            _created.Add(host);
            var controller = host.AddComponent<CardPackOpeningSceneController>();
            var general = CardPackVisualCatalog.GeneralPackId;
            var rare = CardPackVisualCatalog.RarePackId;
            int sends = 0, opened = 0;
            controller.InitializeForTest(new Dictionary<string, int> { [general] = 1, [rare] = 55 },
                (id, count, _) =>
                {
                    sends++;
                    opened = count;
                    return Task.FromResult(new OpenCardPackResponse
                    {
                        PackId = id, OpenedCount = count, CardIds = Enumerable.Repeat("Goblin", count * 5).ToArray(),
                        PackInventory = new[] { new PackInventoryItemDto { PackId = general, Quantity = 1 },
                            new PackInventoryItemDto { PackId = rare, Quantity = 55 - count } }
                    });
                });
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var request = controller.GetType().GetMethod("BeginRequest",flags).Invoke(controller,null);
            controller.AltarView.SimulateTearProgress(.96f,true);
            Assert.That(controller.AltarView.Phase, Is.EqualTo(CardPackAltarPhase.Staged));
            controller.GetType().GetMethod("EndRequest",flags).Invoke(controller,new[] { request });
            controller.SelectPackFromShelf(rare);
            controller.MassOpenCurrentPackFromUi();
            controller.AltarView.SimulateTearProgress(.96f,true);
            controller.SelectPackFromShelf(general);
            Assert.That(controller.StagedPackId, Is.EqualTo(rare));
            controller.ReturnFromUi();
            Assert.That(sends, Is.Zero);
            Assert.That(controller.IsMassOpenButtonVisible, Is.True);
            controller.MassOpenCurrentPackFromUi();
            Button Find(string key) => host.GetComponentsInChildren<Button>(true).Single(b => b.name == key);
            Assert.That(Find("Plus").interactable, Is.False);
            Find("Minus").onClick.Invoke();
            Find("Maximum").onClick.Invoke();
            Find("Minus").onClick.Invoke();
            Find("ConfirmBatch").onClick.Invoke();
            controller.GetType().GetMethod("ConfirmBatch",flags).Invoke(controller,null);
            Assert.That(sends, Is.EqualTo(1));
            Assert.That(opened, Is.EqualTo(49));
            Assert.That(controller.AltarView.Phase, Is.EqualTo(CardPackAltarPhase.BatchSummary));
            controller.OnConfirmRevealClicked();
            Assert.That(controller.StagedPackId, Is.EqualTo(rare));
            Assert.That(controller.CurrentStatusText, Is.Empty);
            controller.AltarView.SimulateTearProgress(.95f,true);
            controller.AltarView.CompleteRevealImmediatelyForTests();
            controller.OnConfirmRevealClicked();
            Assert.That(controller.StagedPackId, Is.EqualTo(rare));
            Assert.That(controller.CurrentStatusText, Is.Empty);
            Assert.That(sends, Is.EqualTo(2));
        }

        [Test]
        public void PackRecovery_CancelsOlderInventoryRefreshAndDiscardsItsCompletion()
        {
            var host = new GameObject("PackRecoveryTest");
            _created.Add(host);
            var controller = host.AddComponent<CardPackOpeningSceneController>();
            controller.InitializeForTest(new Dictionary<string, int> { [CardPackVisualCatalog.GeneralPackId] = 3 },
                (id, count, ct) => Task.FromResult<OpenCardPackResponse>(null));
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = controller.GetType();
            var stale = (System.Threading.CancellationTokenSource)type.GetMethod("BeginRequest", flags).Invoke(controller, null);
            var token = stale.Token;
            type.GetField("_loadingInventory", flags).SetValue(controller, true);
            type.GetMethod("OnOperationResolved", flags).Invoke(controller,
                new object[] { ServerPackOpeningClient.OperationType, null, true, null });
            Assert.That(token.IsCancellationRequested, Is.True);
            var next = type.GetMethod("BeginRequest", flags).Invoke(controller, null);
            type.GetMethod("EndRequest", flags).Invoke(controller, new object[] { stale });
            Assert.That(type.GetField("_requestCancellation", flags).GetValue(controller), Is.SameAs(next));
            type.GetMethod("EndRequest", flags).Invoke(controller, new[] { next });
        }

        [Test]
        public void PackReceipt_RejectsWrongKindCountAndIncompleteOrReorderedCards()
        {
            var validate = typeof(ServerPackOpeningClient).GetMethod("ValidateRequestedPacks", BindingFlags.Static | BindingFlags.NonPublic);
            const string pack = CardPackVisualCatalog.GeneralPackId;
            var entry = new OpenedPackBatchEntryDto { PackId = pack,
                Cards = Enumerable.Range(0,5).Select(i => new OpenedCardResultDto { CardId = "Card" + i }).ToArray() };
            var response = new OpenCardPackResponse { PackId = pack, OpenedCount = 1, Packs = new[] { entry },
                CardIds = entry.Cards.Select(c => c.CardId).ToArray() };
            void Check() => validate.Invoke(null, new object[] { response, pack, 1 });
            void Reject() => Assert.That(Assert.Throws<TargetInvocationException>(Check).InnerException,
                Is.TypeOf<InvalidOperationException>());
            Assert.DoesNotThrow(Check);
            response.OpenedCount = 2;
            Reject();
            response.OpenedCount = 1;
            response.PackId = CardPackVisualCatalog.RarePackId;
            Reject();
            response.PackId = pack;
            entry.PackId = CardPackVisualCatalog.RarePackId;
            Reject();
            entry.PackId = pack;
            Array.Reverse(response.CardIds);
            Reject();
            Array.Reverse(response.CardIds);
            entry.Cards = entry.Cards.Take(4).ToArray();
            Reject();
        }

        [Test]
        public void CardPackOpeningScene_ExistsInBuildSettings_AndLoadsControllerCleanly()
        {
            var inBuild = EditorBuildSettings.scenes.Any(s => s.enabled && s.path == "Assets/CardPackOpening_VSlice.unity");
            Assert.That(inBuild, Is.True, "Assets/CardPackOpening_VSlice.unity must be enabled in EditorBuildSettings.");

            var scene = EditorSceneManager.OpenScene("Assets/CardPackOpening_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var controllers = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<CardPackOpeningSceneController>(true)).ToArray();
                Assert.That(controllers.Length, Is.EqualTo(1));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void ActualStartScene_AddsCardPacksButtonRightAfterShopWithUnopenedCount()
        {
            var scene = EditorSceneManager.OpenScene("Assets/GameStart_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                var start = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GameStartSceneController>(true)).Single();
                var materialize = start.GetType().GetMethod("MaterializeMissingStartUiObjects", BindingFlags.Instance | BindingFlags.NonPublic);
                materialize.Invoke(start, null);
                materialize.Invoke(start, null);

                var button = start.CardPacksButton;
                Assert.That(button, Is.Not.Null);
                var siblings = button.transform.parent.Cast<Transform>().ToArray();
                Assert.That(siblings.Count(t => t.name == GameStartSceneController.CardPacksButtonName), Is.EqualTo(1));
                // 2026-12-14 icon menu: the saved scene keeps its own sibling order, so the bottom row
                // (Shop, Card Packs, Owned Cards) is checked by position instead of sibling index.
                var shop = (RectTransform)siblings.First(t => t.name == "ShopButton");
                var owned = (RectTransform)siblings.First(t => t.name == "OwnedCardsButton");
                var packs = (RectTransform)button.transform;
                Assert.That(packs.anchoredPosition.y, Is.EqualTo(shop.anchoredPosition.y).Within(0.01f));
                Assert.That(packs.anchoredPosition.x, Is.GreaterThan(shop.anchoredPosition.x));
                Assert.That(packs.anchoredPosition.x, Is.LessThan(owned.anchoredPosition.x));
                Assert.That(button.onClick.GetPersistentEventCount(), Is.Zero);
                Assert.That(button.GetComponentInChildren<Text>(true).text, Does.StartWith("카드팩"));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void RunRewardRevealView_ShowsOpenPacksShortcutButtonForUnopenedPackRewards()
        {
            var canvas = new GameObject("RunRewardPackBtnTest", typeof(RectTransform), typeof(Canvas));
            _created.Add(canvas);
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920f, 1080f);
            var openPacksClicks = 0;
            var view = RunRewardRevealView.Create((RectTransform)canvas.transform, () => { }, () => { }, () => openPacksClicks++);
            view.ShowClosed(5, 3, true);
            Assert.That(view.TryBeginOpening(), Is.True);
            view.SetReceipt(RunRewardDisplayContent.Build(new RewardGrantDto
            {
                ResourceGoldDelta = 50,
                StardustDelta = 1,
                PackRewardItems = new[]
                {
                    new RewardItemDto { Id = "general_5", Count = 3 },
                    new RewardItemDto { Id = "rarity_common_5", Count = 1 },
                    new RewardItemDto { Id = "rarity_uncommon_5", Count = 1 },
                }
            }, 5, 3, 150));

            var advance = typeof(RunRewardRevealView).GetMethod("Advance", BindingFlags.Instance | BindingFlags.NonPublic);
            advance.Invoke(view, new object[] { 2f });
            advance.Invoke(view, new object[] { 0.5f });

            Assert.That(view.Phase, Is.EqualTo(RunRewardRevealPhase.Rewards));
            var openBtn = view.GetComponentsInChildren<Button>(true).Single(b => b.name == "OpenPacks");
            Assert.That(openBtn.gameObject.activeSelf, Is.True);
            Assert.That(openBtn.interactable, Is.True);
            Assert.That(openBtn.GetComponentInChildren<Text>(true).text, Is.EqualTo("카드팩 개봉 (5개)"));
            openBtn.onClick.Invoke();
            Assert.That(openPacksClicks, Is.EqualTo(1));
            Assert.That(view.Phase, Is.EqualTo(RunRewardRevealPhase.Hidden));
        }

        [Test]
        public void Tutorial_NeverRoutesToCardPackOpeningAndTopicFourOnlyExplainsShopAndOwnedCards()
        {
            // CC-20261218-07: the pack-opening, tear and upgrade practices were removed from the tutorial.
            var host = new GameObject("TutorialShopTopicTest");
            _created.Add(host);
            var tutorial = host.AddComponent<TutorialSceneController>();
            tutorial.ConfigurePracticeCatalog(AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset"));
            tutorial.ConfigureReturnAction(() => { });
            tutorial.Initialize();
            var session = tutorial.Session;
            var desiredScene = typeof(TutorialSceneController).GetProperty("DesiredPracticeSceneName", BindingFlags.Instance | BindingFlags.NonPublic);
            var presentStep = typeof(TutorialSceneController).GetMethod("PresentStep", BindingFlags.Instance | BindingFlags.NonPublic);

            var route = new List<string>();
            for (var attempts = 0; attempts < session.StepCount * 2; attempts++)
            {
                var scene = (string)desiredScene.GetValue(tutorial);
                if (route.Count == 0 || route[route.Count - 1] != scene) route.Add(scene);
                if (session.IsComplete) break;
                if (!session.WaitingForAction) { Assert.That(session.TryAdvance(), Is.True); continue; }
                Assert.That(session.PerformAction(session.CurrentStep.RequiredAction, 0), Is.True, session.CurrentStep.RequiredAction.ToString());
            }
            Assert.That(session.IsComplete, Is.True);
            Assert.That(route, Is.EqualTo(new[] { "GameStart_VSlice", "DeckBuilding_VSlice", "Draft_VSlice", "GameStart_VSlice",
                "Battle_VSlice", "Shop_VSlice", "OwnedCards_VSlice", "GameStart_VSlice" }));

            var shopScene = EditorSceneManager.OpenScene("Assets/Shop_VSlice.unity", OpenSceneMode.Additive);
            var ownedScene = EditorSceneManager.OpenScene("Assets/OwnedCards_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                Assert.That(session.SelectChapter(TutorialSession.ShopChapter), Is.True);
                tutorial.AttachPracticeScene(shopScene);
                var shop = shopScene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ShopSceneController>(true)).Single();
                var step = session.StepIndex;
                Assert.That(shop.TutorialPurchasePackButtonRect.GetComponent<Button>().interactable, Is.False);
                shop.PurchaseCardPackFromUi();
                Assert.That(session.StepIndex, Is.EqualTo(step), "The shop is explained only; buying is not a lesson action.");
                Assert.That(session.WaitingForAction, Is.False);

                Assert.That(session.TryAdvance(), Is.True);
                Assert.That(session.CurrentStep.Cue, Is.EqualTo(TutorialCue.ShopPacks));
                Assert.That(session.TryAdvance(), Is.True);
                Assert.That(session.CurrentStep.Cue, Is.EqualTo(TutorialCue.CollectionIntro));
                tutorial.AttachPracticeScene(ownedScene);
                var owned = ownedScene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Project333.Runtime.Presentation.OwnedCards.OwnedCardsSceneController>(true)).Single();
                Assert.That(owned.IsCardDetailOpen, Is.False);
                owned.SelectCardFromGrid(TutorialUpgradePractice.CardId);
                Assert.That(owned.IsCardDetailOpen, Is.False, "Selecting a card is not a lesson action any more.");

                Assert.That(session.TryAdvance(), Is.True);
                Assert.That(session.CurrentStep.Cue, Is.EqualTo(TutorialCue.CollectionDetail));
                presentStep.Invoke(tutorial, null);
                Assert.That(owned.IsCardDetailOpen, Is.True, "The tutorial opens the Goblin detail to show Level Up.");
                Assert.That(owned.TutorialUpgradeButtonRect, Is.Not.Null);
                Assert.That(owned.TutorialUpgradeButtonRect.GetComponent<Button>().interactable, Is.False);
                owned.UpgradeSelectedCardFromUi();
                Assert.That(session.UpgradePractice.Level, Is.Zero);
                Assert.That(session.UpgradePractice.Copies, Is.EqualTo(3));
                Assert.That(session.CurrentStep.Cue, Is.EqualTo(TutorialCue.CollectionDetail));
            }
            finally
            {
                EditorSceneManager.CloseScene(ownedScene, true);
                EditorSceneManager.CloseScene(shopScene, true);
            }
        }

        [Test]
        public void JsonUtilityRoundTrip_ParsesServerShopInventoryAndPackOpenPayloadsInBothCasings()
        {
            var validateShop = typeof(ServerShopClient).GetMethod("ValidateReceipt", BindingFlags.Static | BindingFlags.NonPublic);
            var validateOpen = typeof(ServerPackOpeningClient).GetMethod("ValidateOpeningReceipt", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(validateShop, Is.Not.Null);
            Assert.That(validateOpen, Is.Not.Null);

            // Exact PascalCase payload emitted by Program.cs Results.Json(..., jsonOptions)
            const string pascalShopJson =
                "{\"RequestId\":\"11111111-1111-4111-8111-111111111111\",\"Replayed\":false,\"ResourceGoldCost\":33," +
                "\"Account\":{\"Id\":\"22222222-2222-4222-8222-222222222222\"},\"Wallet\":{\"ResourceGold\":100,\"Tickets\":3,\"Stardust\":1}," +
                "\"CardIds\":[],\"SurplusGold\":0,\"SurplusConversions\":[],\"PackId\":\"general_5\",\"PackCount\":1," +
                "\"PackInventory\":[{\"PackId\":\"general_5\",\"Quantity\":1}]}";
            // Alternate camelCase payload
            const string camelShopJson =
                "{\"requestId\":\"11111111-1111-4111-8111-111111111111\",\"replayed\":false,\"resourceGoldCost\":33," +
                "\"account\":{\"id\":\"22222222-2222-4222-8222-222222222222\"},\"wallet\":{\"resourceGold\":100,\"tickets\":3,\"stardust\":1}," +
                "\"cardIds\":[],\"surplusGold\":0,\"surplusConversions\":[],\"packId\":\"general_5\",\"packCount\":1," +
                "\"packInventory\":[{\"packId\":\"general_5\",\"quantity\":1}]}";

            foreach (var shopJson in new[] { pascalShopJson, camelShopJson })
            {
                var purchase = JsonUtility.FromJson<CardPackPurchaseResponse>(shopJson);
                Assert.That(purchase.IsInventoryPurchase, Is.True);
                Assert.That(purchase.ResolvedPackId, Is.EqualTo("general_5"));
                Assert.That(purchase.ResolvedPackCount, Is.EqualTo(1));
                Assert.That(purchase.ResolvedCardIds.Count, Is.EqualTo(0));
                Assert.That(purchase.ResolvedPackInventory.Count, Is.EqualTo(1));
                Assert.That(purchase.ResolvedPackInventory[0].ResolvedPackId, Is.EqualTo("general_5"));
                Assert.That(purchase.ResolvedPackInventory[0].ResolvedQuantity, Is.EqualTo(1));
                Assert.DoesNotThrow(() => validateShop.Invoke(null, new object[]
                    { purchase, "11111111-1111-4111-8111-111111111111", "22222222-2222-4222-8222-222222222222" }));
            }

            const string pascalOpenJson =
                "{\"RequestId\":\"33333333-3333-4333-8333-333333333333\",\"Replayed\":false,\"PackId\":\"rarity_legendary_5\",\"OpenedCount\":1," +
                "\"Account\":{\"Id\":\"22222222-2222-4222-8222-222222222222\"},\"Wallet\":{\"ResourceGold\":110,\"Tickets\":3,\"Stardust\":1}," +
                "\"Packs\":[{\"PackId\":\"rarity_legendary_5\",\"Cards\":[{\"CardId\":\"RedDragon\",\"IsNew\":true,\"CopyCountBefore\":0,\"UpgradeLevelBefore\":0,\"ConvertedToGold\":false,\"ConversionGold\":0}]}]," +
                "\"CardIds\":[\"RedDragon\"],\"SurplusGold\":10,\"SurplusConversions\":[{\"CardId\":\"BlueDragon\",\"Copies\":1,\"Gold\":10}]," +
                "\"RemainingPackCount\":0,\"PackInventory\":[]}";
            const string camelOpenJson =
                "{\"requestId\":\"33333333-3333-4333-8333-333333333333\",\"replayed\":false,\"packId\":\"rarity_legendary_5\",\"openedCount\":1," +
                "\"account\":{\"id\":\"22222222-2222-4222-8222-222222222222\"},\"wallet\":{\"resourceGold\":110,\"tickets\":3,\"stardust\":1}," +
                "\"packs\":[{\"packId\":\"rarity_legendary_5\",\"cards\":[{\"cardId\":\"RedDragon\",\"isNew\":true,\"copyCountBefore\":0,\"upgradeLevelBefore\":0,\"convertedToGold\":false,\"conversionGold\":0}]}]," +
                "\"cardIds\":[\"RedDragon\"],\"surplusGold\":10,\"surplusConversions\":[{\"cardId\":\"BlueDragon\",\"copies\":1,\"gold\":10}]," +
                "\"remainingPackCount\":0,\"packInventory\":[]}";

            foreach (var openJson in new[] { pascalOpenJson, camelOpenJson })
            {
                var opened = JsonUtility.FromJson<OpenCardPackResponse>(openJson);
                Assert.That(opened.ResolvedPackId, Is.EqualTo("rarity_legendary_5"));
                Assert.That(opened.ResolvedOpenedCount, Is.EqualTo(1));
                Assert.That(opened.ResolvedPacks.Count, Is.EqualTo(1));
                Assert.That(opened.ResolvedPacks[0].ResolvedCards[0].ResolvedCardId, Is.EqualTo("RedDragon"));
                Assert.That(opened.ResolvedPacks[0].ResolvedCards[0].ResolvedIsNew, Is.True);
                Assert.That(opened.ResolvedSurplusGold, Is.EqualTo(10));
                Assert.That(opened.ResolvedSurplusConversions.Length, Is.EqualTo(1));
                Assert.DoesNotThrow(() => validateOpen.Invoke(null, new object[]
                    { opened, "33333333-3333-4333-8333-333333333333", "22222222-2222-4222-8222-222222222222" }));
            }
        }

        [Test]
        public void TearMeshGraphic_KeepsLowerBodyStationary_InterlocksIntactSide_AndPeelsOnlyUpperStrip()
        {
            // Verify tight crop centering across all 6 dedicated packs (fixes +53px CardPackClosed cell offset).
            foreach (var spec in CardPackVisualCatalog.AllSpecs)
            {
                var sprites = CardPackVisualCatalog.LoadSprites(spec.PackId);
                Assert.That(sprites.CroppedClosed, Is.Not.Null, spec.PackId);
                Assert.That(sprites.CroppedClosed.rect.width, Is.EqualTo(CardPackTearMeshGraphic.ClosedCropWidthPx).Within(0.5f), spec.PackId);
                Assert.That(sprites.CroppedClosed.rect.height, Is.EqualTo(CardPackTearMeshGraphic.ClosedCropHeightPx).Within(0.5f), spec.PackId);
            }

            var host = new GameObject("TearMeshGeometryTest", typeof(RectTransform), typeof(Canvas));
            _created.Add(host);
            ((RectTransform)host.transform).sizeDelta = new Vector2(1280f, 800f);

            var altar = CardPackTearAltarView.Create((RectTransform)host.transform, null);
            altar.StagePack(CardPackVisualCatalog.GeneralPackId, playSound: false);

            var lower = altar.PackLowerBodyGraphic;
            var upper = altar.PackUpperStripGraphic;
            var mouth = altar.PackInteriorMouthGraphic;
            Assert.That(lower, Is.Not.Null);
            Assert.That(upper, Is.Not.Null);
            Assert.That(mouth, Is.Not.Null);
            Assert.That(lower.PackSprite, Is.SameAs(upper.PackSprite), "Lower and upper halves must split the exact same CardPackClosed sprite.");

            var lowerRootStartPos = lower.rectTransform.parent.GetComponent<RectTransform>().anchoredPosition;
            var lowerSeamAtZero = lower.EvaluateLowerSeamLocalPosition(0.25f);

            // At progress = 0, upper strip and lower body interlock along the entire seam with 0px gap.
            foreach (var u in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
            {
                var lPos = lower.EvaluateLowerSeamLocalPosition(u);
                var uPos = upper.EvaluateUpperSeamLocalPosition(u);
                Assert.That(Vector2.Distance(lPos, uPos), Is.LessThan(0.01f), $"Progress=0 mismatch at u={u}");
            }

            // Tear halfway (0.5): lower body stays completely stationary; right half stays interlocked; left half lifts upward.
            altar.SimulateTearProgress(0.5f, release: false);
            Assert.That(lower.rectTransform.parent.GetComponent<RectTransform>().anchoredPosition, Is.EqualTo(lowerRootStartPos));
            Assert.That(lower.EvaluateLowerSeamLocalPosition(0.25f), Is.EqualTo(lowerSeamAtZero));

            foreach (var u in new[] { 0.5f, 0.75f, 1f })
            {
                var lPos = lower.EvaluateLowerSeamLocalPosition(u);
                var uPos = upper.EvaluateUpperSeamLocalPosition(u);
                Assert.That(Vector2.Distance(lPos, uPos), Is.LessThan(0.05f), $"Intact right side must stay locked at u={u}");
            }

            var liftedLeft0 = upper.EvaluateUpperSeamLocalPosition(0f);
            var liftedLeft25 = upper.EvaluateUpperSeamLocalPosition(0.25f);
            var fixedLeft0 = lower.EvaluateLowerSeamLocalPosition(0f);
            var fixedLeft25 = lower.EvaluateLowerSeamLocalPosition(0.25f);
            Assert.That(liftedLeft25.y, Is.GreaterThan(fixedLeft25.y + 4f), "Torn left side must lift cleanly above lower seam.");
            Assert.That(liftedLeft0.y, Is.GreaterThan(liftedLeft25.y + 8f), "Far left tip must peel higher than midpoint.");

            // Verify actual mesh generation succeeds cleanly with valid vertices and triangles for all 3 parts.
            var populate = typeof(CardPackTearMeshGraphic).GetMethod(
                "OnPopulateMesh",
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[] { typeof(VertexHelper) },
                null);
            Assert.That(populate, Is.Not.Null);
            foreach (var graphic in new[] { lower, upper, mouth })
            {
                using var vh = new VertexHelper();
                Assert.DoesNotThrow(() => populate.Invoke(graphic, new object[] { vh }));
                Assert.That(vh.currentVertCount, Is.GreaterThan(10), graphic.name + " vertex count");
                Assert.That(vh.currentIndexCount, Is.GreaterThan(12), graphic.name + " index count");
            }
        }

        [Test]
        public void BurstAndFlipVfx_UsesOpponentCardBack2_LandsSeamlessly_AndTriggersRarityEscalation()
        {
            var host = new GameObject("Phase2And3VfxTest", typeof(RectTransform), typeof(Canvas));
            _created.Add(host);
            ((RectTransform)host.transform).sizeDelta = new Vector2(1280f, 800f);

            var altar = CardPackTearAltarView.Create((RectTransform)host.transform, null);
            Assert.That(altar.CardBackSprite, Is.Not.Null);
            Assert.That(altar.CardBackSprite.name, Is.EqualTo("OpponentCardBack2"));

            // Every flying card & reveal slot back face must use OpponentCardBack2.
            var flyingImages = altar.GetComponentsInChildren<Image>(true)
                .Where(img => img.name == "CardBackArt" || img.name == "BackFace")
                .ToArray();
            Assert.That(flyingImages.Length, Is.EqualTo(10));
            foreach (var img in flyingImages)
                Assert.That(img.sprite, Is.SameAs(altar.CardBackSprite), img.name);

            // Soft 9-Slice rounded glow frames must exist on all 5 slots (no old 4-bar edges).
            var auraFrames = altar.GetComponentsInChildren<Image>(true).Where(img => img.name == "OuterAuraFrame").ToArray();
            Assert.That(auraFrames.Length, Is.EqualTo(5));
            foreach (var frame in auraFrames)
                Assert.That(frame.type, Is.EqualTo(Image.Type.Sliced));

            altar.StagePack(CardPackVisualCatalog.LegendaryPackId, playSound: false);
            altar.SimulateTearProgress(0.96f, release: true);

            var surplusGold = 0L;
            var allRevealed = 0;
            altar.SurplusGoldRevealed += g => surplusGold += g;
            altar.AllCardsRevealed += () => allRevealed++;

            var items = new[]
            {
                new CardPackOpenedDisplayItem("Goblin", "고블린", CardRarity.Common, null, false, 1, false, 0),
                new CardPackOpenedDisplayItem("ManaPond", "마나의 샘", CardRarity.Uncommon, null, false, 2, false, 0),
                new CardPackOpenedDisplayItem("OrcChieftain", "오크 족장", CardRarity.Rare, null, true, 0, false, 0),
                new CardPackOpenedDisplayItem("GaebangChief", "개방 방주", CardRarity.Unique, null, true, 0, false, 0),
                new CardPackOpenedDisplayItem("RedDragon", "레드 드래곤", CardRarity.Legendary, null, false, 43, true, 10),
            };
            altar.PresentSinglePackResults(items);
            Assert.That(altar.Phase, Is.EqualTo(CardPackAltarPhase.Bursting));

            // Advance burst past charge -> explosion -> 5-card flight -> landing in small deterministic steps.
            var updateBurst = typeof(CardPackTearAltarView).GetMethod("UpdateBurstAnimation", BindingFlags.Instance | BindingFlags.NonPublic);
            var phaseElapsedField = typeof(CardPackTearAltarView).GetField("_phaseElapsed", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(updateBurst, Is.Not.Null);
            Assert.That(phaseElapsedField, Is.Not.Null);

            for (var step = 0; step < 30 && altar.Phase == CardPackAltarPhase.Bursting; step++)
            {
                phaseElapsedField.SetValue(altar, (float)phaseElapsedField.GetValue(altar) + 0.04f);
                updateBurst.Invoke(altar, new object[] { 0.04f });
            }
            Assert.That(altar.Phase, Is.EqualTo(CardPackAltarPhase.Revealing), "Burst must transition cleanly to Revealing.");

            // Flip all 5 in ascending rarity order and step UpdateRevealSlots through charge, hit-stop, 2.5D flip & settle.
            altar.FlipAllRemaining();
            var updateReveal = typeof(CardPackTearAltarView).GetMethod("UpdateRevealSlots", BindingFlags.Instance | BindingFlags.NonPublic);
            var updateSparks = typeof(CardPackTearAltarView).GetMethod("UpdateRevealSparks", BindingFlags.Instance | BindingFlags.NonPublic);
            var updateEmbers = typeof(CardPackTearAltarView).GetMethod("UpdateLegendaryEmbers", BindingFlags.Instance | BindingFlags.NonPublic);
            var updateSpotlight = typeof(CardPackTearAltarView).GetMethod("UpdateLegendarySpotlight", BindingFlags.Instance | BindingFlags.NonPublic);
            for (var step = 0; step < 80; step++)
            {
                updateReveal.Invoke(altar, new object[] { 0.03f });
                updateSparks.Invoke(altar, new object[] { 0.03f });
                updateEmbers.Invoke(altar, new object[] { 0.03f });
                updateSpotlight.Invoke(altar, new object[] { 0.03f });
            }

            Assert.That(altar.IsAllFlipped, Is.True);
            Assert.That(surplusGold, Is.EqualTo(10L));
            Assert.That(allRevealed, Is.EqualTo(1));

            // Dual spinning altar rings and central spotlight fade out completely when a pack opens, and fade back in after Confirm (StagePack).
            var updateAmbient = typeof(CardPackTearAltarView).GetMethod("UpdateAltarAmbient", BindingFlags.Instance | BindingFlags.NonPublic);
            var ringOuter = (Image)typeof(CardPackTearAltarView).GetField("_altarRingOuter", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(altar);
            var ringInner = (Image)typeof(CardPackTearAltarView).GetField("_altarRingInner", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(altar);
            var backdropGlow = (Image)typeof(CardPackTearAltarView).GetField("_stageBackdropGlow", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(altar);
            Assert.That(ringOuter, Is.Not.Null);
            Assert.That(ringInner, Is.Not.Null);
            Assert.That(backdropGlow, Is.Not.Null);

            for (var i = 0; i < 20; i++) updateAmbient.Invoke(altar, new object[] { 0.05f });
            Assert.That(ringOuter.color.a, Is.EqualTo(0f).Within(0.001f), "Outer altar ring must fade out during reveal.");
            Assert.That(ringInner.color.a, Is.EqualTo(0f).Within(0.001f), "Inner altar ring must fade out during reveal.");
            Assert.That(backdropGlow.color.a, Is.EqualTo(0f).Within(0.001f), "Central spotlight glow must fade out during reveal.");
            Assert.That(ringOuter.enabled, Is.False);
            Assert.That(ringInner.enabled, Is.False);
            Assert.That(backdropGlow.enabled, Is.False);

            // Confirming returns to Staged (or Empty) -> rings & spotlight stay hidden at t=0 then fade back in smoothly.
            altar.StagePack(CardPackVisualCatalog.GeneralPackId, playSound: false);
            Assert.That(ringOuter.color.a, Is.EqualTo(0f).Within(0.001f), "Rings must fade in smoothly, not snap instantly.");
            Assert.That(backdropGlow.color.a, Is.EqualTo(0f).Within(0.001f), "Spotlight must fade in smoothly, not snap instantly.");
            for (var i = 0; i < 20; i++) updateAmbient.Invoke(altar, new object[] { 0.05f });
            Assert.That(ringOuter.enabled, Is.True);
            Assert.That(ringInner.enabled, Is.True);
            Assert.That(backdropGlow.enabled, Is.True);
            Assert.That(ringOuter.color.a, Is.GreaterThan(0.55f), "Outer altar ring must return after Confirm.");
            Assert.That(ringInner.color.a, Is.GreaterThan(0.45f), "Inner altar ring must return after Confirm.");
            Assert.That(backdropGlow.color.a, Is.GreaterThan(0.25f), "Central spotlight glow must return after Confirm.");
        }

        [Test]
        public void ShopScene_WalletStaysLeftOfOpenCardPacksButton_EvenAfterHeaderLayoutUpdate()
        {
            var shopScene = EditorSceneManager.OpenScene("Assets/Shop_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                foreach (var root in shopScene.GetRootGameObjects())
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

                var shop = shopScene.GetRootGameObjects()
                    .SelectMany(g => g.GetComponentsInChildren<ShopSceneController>(true))
                    .Single();
                shop.EnsureEditableHierarchy();

                var accountText = (Text)typeof(ShopSceneController)
                    .GetField("_accountText", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(shop);
                var openPacksButton = (Button)typeof(ShopSceneController)
                    .GetField("_openCardPacksButton", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(shop);
                var backButton = (Button)typeof(ShopSceneController)
                    .GetField("_backButton", BindingFlags.Instance | BindingFlags.NonPublic)
                    .GetValue(shop);

                Assert.That(accountText, Is.Not.Null);
                Assert.That(openPacksButton, Is.Not.Null);
                Assert.That(backButton, Is.Not.Null);
                openPacksButton.gameObject.SetActive(true);
                typeof(ShopSceneController).GetMethod("RefreshPackBadge", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(shop, new object[] { 999 });

                // Simulate AccountWalletHeaderLayout.Update() running every frame in Play Mode.
                var headerLayout = accountText.GetComponent<AccountWalletHeaderLayout>();
                Assert.That(headerLayout, Is.Not.Null);
                headerLayout.ApplyLayout();
                Canvas.ForceUpdateCanvases();

                var header = (RectTransform)accountText.transform.parent;
                var corners = new Vector3[4];
                Rect BoundsInHeader(RectTransform target)
                {
                    target.GetWorldCorners(corners);
                    var bl = header.InverseTransformPoint(corners[0]);
                    var tr = header.InverseTransformPoint(corners[2]);
                    return Rect.MinMaxRect(bl.x, bl.y, tr.x, tr.y);
                }

                var walletBounds = BoundsInHeader(accountText.rectTransform);
                var packBtnBounds = BoundsInHeader((RectTransform)openPacksButton.transform);
                var badgeBounds = BoundsInHeader((RectTransform)openPacksButton.transform.Find("PackCountBadge"));
                Assert.That(badgeBounds.xMax, Is.LessThanOrEqualTo(packBtnBounds.xMax),
                    "The pack count must not protrude into the fixed-size settings area on narrower screens.");
                var backBtnBounds = BoundsInHeader((RectTransform)backButton.transform);

                // BackButton moved to unified top-left (24, -24, 86x86); OpenCardPacksButton sits on top-right next to GearButton.
                Assert.That(backBtnBounds.xMin, Is.EqualTo(header.rect.xMin + 24f).Within(0.5f));
                Assert.That(backBtnBounds.width, Is.EqualTo(86f).Within(0.5f));
                Assert.That(walletBounds.Overlaps(packBtnBounds), Is.False,
                    $"Wallet {walletBounds} must not overlap OpenCardPacksButton {packBtnBounds}.");
                Assert.That(walletBounds.Overlaps(backBtnBounds), Is.False,
                    $"Wallet {walletBounds} must not overlap top-left BackButton {backBtnBounds}.");
                Assert.That(walletBounds.xMax, Is.LessThanOrEqualTo(packBtnBounds.xMin - 20f),
                    "Wallet must stay cleanly to the left of OpenCardPacksButton after HeaderLayout.ApplyLayout.");
                Assert.That(packBtnBounds.xMax, Is.EqualTo(header.rect.xMax - 130f).Within(0.5f),
                    "OpenCardPacksButton sits cleanly in the right header slot next to GearButton.");

                // When OpenCardPacksButton is hidden (e.g., Tutorial), wallet snaps cleanly next to GearButton (-130).
                openPacksButton.gameObject.SetActive(false);
                headerLayout.ApplyLayout();
                var tutorialWalletBounds = BoundsInHeader(accountText.rectTransform);
                Assert.That(tutorialWalletBounds.xMax, Is.EqualTo(header.rect.xMax - 130f).Within(0.5f));
            }
            finally
            {
                EditorSceneManager.CloseScene(shopScene, true);
            }
        }

        [Test]
        public void SinglePackReveal_DisplaysCurrentLevelUpgradeProgress_SequentiallyAcrossDuplicateDraws()
        {
            EconomyConfigState.ResetForTests();
            try
            {
                // Lv.1 Goblin (needs 10 copies for Lv.2) with 3 copies before -> two draws show "4/10" then "5/10".
                var firstGoblin = new CardPackOpenedDisplayItem("Goblin", "고블린", CardRarity.Common, null, false, 3, false, 0, upgradeLevelBefore: 1);
                var secondGoblin = new CardPackOpenedDisplayItem("Goblin", "고블린", CardRarity.Common, null, false, 4, false, 0, upgradeLevelBefore: 1);
                var readyLv0 = new CardPackOpenedDisplayItem("ManaPond", "마나의 샘", CardRarity.Uncommon, null, false, 2, false, 0, upgradeLevelBefore: 0);
                var readyLv2 = new CardPackOpenedDisplayItem("OrcChieftain", "오크 족장", CardRarity.Rare, null, false, 29, false, 0, upgradeLevelBefore: 2);
                var freshLv1 = new CardPackOpenedDisplayItem("Hero", "용사", CardRarity.Legendary, null, false, 0, false, 0, upgradeLevelBefore: 1);
                var newCard = new CardPackOpenedDisplayItem("BlueDragon", "블루 드래곤", CardRarity.Legendary, null, true, 0, false, 0, upgradeLevelBefore: 0);
                var surplus = new CardPackOpenedDisplayItem("RedDragon", "레드 드래곤", CardRarity.Legendary, null, false, 43, true, 10, upgradeLevelBefore: 2);
                var nonUpgradeable = new CardPackOpenedDisplayItem("Mayhem", "아수라장", CardRarity.Rare, null, false, 1, false, 0, upgradeLevelBefore: 0, isUpgradeable: false);

                Assert.That(CardPackTearAltarView.FormatSlotStatusText(firstGoblin, out var firstColor), Is.EqualTo("4/10"));
                Assert.That(CardPackTearAltarView.FormatSlotStatusText(secondGoblin, out var secondColor), Is.EqualTo("5/10"));
                Assert.That(firstColor, Is.EqualTo(secondColor));

                Assert.That(CardPackTearAltarView.FormatSlotStatusText(readyLv0, out var readyColor0), Is.EqualTo("3/3"));
                Assert.That(CardPackTearAltarView.FormatSlotStatusText(readyLv2, out var readyColor2), Is.EqualTo("30/30"));
                Assert.That(readyColor0.g, Is.GreaterThan(firstColor.g), "Ready-to-upgrade progress should highlight green.");
                Assert.That(readyColor2, Is.EqualTo(readyColor0));

                Assert.That(CardPackTearAltarView.FormatSlotStatusText(freshLv1, out _), Is.EqualTo("1/10"));
                Assert.That(CardPackTearAltarView.FormatSlotStatusText(newCard, out _), Is.Empty);
                Assert.That(CardPackTearAltarView.FormatSlotStatusText(surplus, out _), Is.EqualTo("+10"));
                Assert.That(CardPackTearAltarView.FormatSlotStatusText(nonUpgradeable, out _),
                    Is.EqualTo(After333Localization.Tf("pack.slot_owned", 2)));

                // Server /me economy config override (e.g. Lv.1 -> Lv.2 requires 12 copies) must be reflected.
                EconomyConfigState.Apply(new EconomyConfigDto
                {
                    Version = 1,
                    UpgradeCosts = new[]
                    {
                        new EconomyUpgradeCostDto { LevelFrom = 1, LevelTo = 2, Copies = 12, Gold = 100, Stardust = 5 }
                    }
                });
                Assert.That(CardPackTearAltarView.FormatSlotStatusText(firstGoblin, out _), Is.EqualTo("4/12"));
                Assert.That(CardPackTearAltarView.FormatSlotStatusText(secondGoblin, out _), Is.EqualTo("5/12"));
            }
            finally
            {
                EconomyConfigState.ResetForTests();
            }
        }

        [Test]
        public void OpeningController_SinglePackReveal_PropagatesUpgradeLevelBeforeAndSurvivesLanguageSwitch()
        {
            EconomyConfigState.ResetForTests();
            After333Localization.ResetForTests(GameLanguage.Korean);
            try
            {
                var host = new GameObject("PackRevealProgressHost");
                _created.Add(host);
                var controller = host.AddComponent<CardPackOpeningSceneController>();
                var general = CardPackVisualCatalog.GeneralPackId;
                controller.InitializeForTest(
                    new Dictionary<string, int> { { general, 1 } },
                    (packId, count, _) => System.Threading.Tasks.Task.FromResult(new OpenCardPackResponse
                    {
                        PackId = packId,
                        OpenedCount = 1,
                        CardIds = new[] { "Goblin", "ManaPond", "Goblin", "BlueDragon", "RedDragon" },
                        PackInventory = Array.Empty<PackInventoryItemDto>(),
                        Packs = new[]
                        {
                            new OpenedPackBatchEntryDto
                            {
                                PackId = packId,
                                Cards = new[]
                                {
                                    new OpenedCardResultDto { CardId = "Goblin", IsNew = false, CopyCountBefore = 3, UpgradeLevelBefore = 1 },
                                    new OpenedCardResultDto { CardId = "ManaPond", IsNew = false, CopyCountBefore = 2, UpgradeLevelBefore = 0 },
                                    new OpenedCardResultDto { CardId = "Goblin", IsNew = false, CopyCountBefore = 4, UpgradeLevelBefore = 1 },
                                    new OpenedCardResultDto { CardId = "BlueDragon", IsNew = true, CopyCountBefore = 0, UpgradeLevelBefore = 0 },
                                    new OpenedCardResultDto { CardId = "RedDragon", IsNew = false, CopyCountBefore = 43, UpgradeLevelBefore = 2, ConvertedToGold = true, ConversionGold = 10 },
                                }
                            }
                        }
                    }));

                controller.AltarView.SimulateTearProgress(0.95f, release: true);
                controller.AltarView.CompleteRevealImmediatelyForTests();

                var statusLabels = controller.AltarView.GetComponentsInChildren<Text>(true)
                    .Where(t => t.name == "CardStatus")
                    .Select(t => t.text)
                    .ToArray();
                Assert.That(statusLabels, Is.EqualTo(new[] { "4/10", "3/3", "5/10", string.Empty, "+10" }));

                After333Localization.SetLanguage(GameLanguage.English, persist: false);
                var englishStatusLabels = controller.AltarView.GetComponentsInChildren<Text>(true)
                    .Where(t => t.name == "CardStatus")
                    .Select(t => t.text)
                    .ToArray();
                Assert.That(englishStatusLabels, Is.EqualTo(new[] { "4/10", "3/3", "5/10", string.Empty, "+10" }));
            }
            finally
            {
                After333Localization.ResetForTests(GameLanguage.Korean);
                EconomyConfigState.ResetForTests();
            }
        }

        [Test]
        public void WorkshopBackdrop_PreservesAspectRatio_AnimatesFiveLights_AndBlocksNoRaycasts()
        {
            var host = new GameObject("WorkshopBackdropTestHost");
            _created.Add(host);
            var controller = host.AddComponent<CardPackOpeningSceneController>();
            controller.InitializeForTest(
                new Dictionary<string, int> { { CardPackVisualCatalog.GeneralPackId, 2 } },
                (_, _, _) => System.Threading.Tasks.Task.FromResult(new OpenCardPackResponse()));

            var backdropContainer = host.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == "BackdropContainer");
            var backdrop = host.GetComponentsInChildren<Image>(true).FirstOrDefault(i => i.name == "Backdrop");
            Assert.That(backdropContainer, Is.Not.Null);
            Assert.That(backdropContainer.GetComponent<RectMask2D>(), Is.Not.Null);
            Assert.That(backdrop, Is.Not.Null);
            Assert.That(backdrop.sprite, Is.Not.Null);
            Assert.That(backdrop.sprite.texture.width, Is.EqualTo(1344));
            Assert.That(backdrop.sprite.texture.height, Is.EqualTo(756));
            Assert.That(backdrop.raycastTarget, Is.False);

            var aspectFitter = backdrop.GetComponent<AspectRatioFitter>();
            Assert.That(aspectFitter, Is.Not.Null);
            Assert.That(aspectFitter.aspectMode, Is.EqualTo(AspectRatioFitter.AspectMode.EnvelopeParent));
            Assert.That(aspectFitter.aspectRatio, Is.EqualTo(16f / 9f).Within(0.001f));

            var halos = (Image[])typeof(CardPackTearAltarView)
                .GetField("_lampHalos", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(controller.AltarView);
            var cores = (Image[])typeof(CardPackTearAltarView)
                .GetField("_flames", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(controller.AltarView);
            Assert.That(halos.Length, Is.EqualTo(5));
            Assert.That(cores.Length, Is.EqualTo(5));
            foreach (var graphic in backdrop.GetComponentsInChildren<Graphic>(true))
                Assert.That(graphic.raycastTarget, Is.False, graphic.name + " must not intercept pointer input.");

            var ambientField = typeof(CardPackTearAltarView).GetField("_ambientTime", BindingFlags.Instance | BindingFlags.NonPublic);
            var tick = typeof(CardPackTearAltarView).GetMethod("TickWorkshop", BindingFlags.Instance | BindingFlags.NonPublic);
            ambientField.SetValue(controller.AltarView, 0.25f);
            tick.Invoke(controller.AltarView, new object[] { 0.05f });
            var alphasT1 = halos.Select(h => h.color.a).ToArray();
            ambientField.SetValue(controller.AltarView, 0.85f);
            tick.Invoke(controller.AltarView, new object[] { 0.05f });
            var alphasT2 = halos.Select(h => h.color.a).ToArray();
            Assert.That(alphasT1.Distinct().Count(), Is.GreaterThanOrEqualTo(3), "Lamps must flicker with independent phases.");
            Assert.That(alphasT2, Is.Not.EqualTo(alphasT1), "Lamp brightness must animate over time.");
        }
    }
}
