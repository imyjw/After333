using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Localization;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    // Battle Scene #15 (Option A + Option C): timed status duration icons right of the occupant stat bar
    // and localized remaining-turn details in the long-press card preview.
    public sealed class StatusDurationDisplayTests
    {
        private const string JsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";

        [SetUp]
        public void SetUp()
        {
            After333Localization.ResetForTests();
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
        }

        [TearDown]
        public void TearDown()
        {
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            After333Localization.ResetForTests();
        }

        [UnityTearDown]
        public IEnumerator ExitPlay()
        {
            if (UnityEngine.Application.isPlaying)
            {
                yield return new ExitPlayMode();
            }
        }

        [Test]
        public void StatusDurationIcons_AreDistinct16PxPointFilteredWithTransparentCornersAndExpectedHues()
        {
            var stun = TileTextView.GetStatusDurationIconSprite(StatusDurationKind.Stun);
            var freeze = TileTextView.GetStatusDurationIconSprite(StatusDurationKind.Freeze);
            var seal = TileTextView.GetStatusDurationIconSprite(StatusDurationKind.Seal);
            var closedDoor = TileTextView.GetStatusDurationIconSprite(StatusDurationKind.ClosedDoorTraining);

            var all = new[] { stun, freeze, seal, closedDoor };
            Assert.That(all.Distinct().Count(), Is.EqualTo(4));
            foreach (var sprite in all)
            {
                Assert.That(sprite, Is.Not.Null);
                Assert.That(sprite.texture, Is.Not.Null);
                Assert.That(sprite.texture.width, Is.EqualTo(16));
                Assert.That(sprite.texture.height, Is.EqualTo(16));
                Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(sprite.texture.GetPixel(0, 0).a, Is.EqualTo(0f), sprite.name + " transparent corner");
            }

            // Dominant hue checks: yellow star (high R+G, low B), sky-blue freeze (high B+G),
            // purple seal (high B+R, lower G), orange hourglass (high R, medium G, low B).
            var stunAvg = AverageOpaqueColor(stun.texture);
            Assert.That(stunAvg.r, Is.GreaterThan(0.6f));
            Assert.That(stunAvg.g, Is.GreaterThan(0.45f));
            Assert.That(stunAvg.b, Is.LessThan(0.4f));

            var freezeAvg = AverageOpaqueColor(freeze.texture);
            Assert.That(freezeAvg.b, Is.GreaterThan(0.55f));
            Assert.That(freezeAvg.g, Is.GreaterThan(0.45f));

            var sealAvg = AverageOpaqueColor(seal.texture);
            Assert.That(sealAvg.b, Is.GreaterThan(sealAvg.g));
            Assert.That(sealAvg.r, Is.GreaterThan(sealAvg.g));

            var closedDoorAvg = AverageOpaqueColor(closedDoor.texture);
            Assert.That(closedDoorAvg.r, Is.GreaterThan(closedDoorAvg.g));
            Assert.That(closedDoorAvg.g, Is.GreaterThan(closedDoorAvg.b));
        }

        [Test]
        public void GameplayCountdowns_AcupointSealFlashbangCryoBlueDragonFrostSealDemonKingAndClosedDoor()
        {
            var flow = CreateFlow(out var state);
            var enemyA = PlaceUnit(state, PlayerId.AI, new TileCoord(0, 0), "enemy-a", "Goblin", 10, 80);
            var enemyB = PlaceUnit(state, PlayerId.AI, new TileCoord(1, 0), "enemy-b", "Goblin", 10, 80);
            var enemyC = PlaceUnit(state, PlayerId.AI, new TileCoord(3, 1), "enemy-c", "Goblin", 10, 80);

            // 1. AcupointSeal: Stun 2 -> 1 -> cleared
            state.Player.Resources.Add(new ResourceSet(10, 10, 10, 10));
            state.Player.Hand.Add(AcupointSealRules.CardId, "hand-acupoint", false);
            flow.ExecuteCommand(PlayerId.Player, new CastScriptedSpellCommand(AcupointSealRules.CardId, PlayerId.AI, enemyA.Position, "hand-acupoint"));
            AssertDurations(enemyA, stun: 2, freeze: 0, seal: 0, closedDoor: 0);

            // 2. Flashbang (untargeted front-row AoE): Stun 1 on enemyB -> cleared on first turn end (enemyA keeps Stun 2)
            state.Player.Hand.Add(FlashbangRules.CardId, "hand-flash", false);
            flow.ExecuteCommand(PlayerId.Player, new CastScriptedSpellCommand(FlashbangRules.CardId, "hand-flash"));
            AssertDurations(enemyA, stun: 2, freeze: 0, seal: 0, closedDoor: 0);
            AssertDurations(enemyB, stun: 1, freeze: 0, seal: 0, closedDoor: 0);

            // 3. CryoGrenade: 2x2 area starting at (3, 0) covers enemyC at (3, 1) -> simultaneous Stun 1 (from Flashbang) + Freeze 2
            state.Player.Hand.Add(CryoGrenadeRules.CardId, "hand-cryo", false);
            flow.ExecuteCommand(PlayerId.Player, new CastScriptedSpellCommand(CryoGrenadeRules.CardId, PlayerId.AI, new TileCoord(3, 0), "hand-cryo"));
            AssertDurations(enemyC, stun: 1, freeze: 2, seal: 0, closedDoor: 0);

            // 4. Closed-Door Training on player Master: 7 -> 6 -> ... -> cleared
            state.Player.Hand.Add(ClosedDoorTrainingRules.CardId, "hand-closed", false);
            flow.ExecuteCommand(PlayerId.Player, new CastScriptedSpellCommand(ClosedDoorTrainingRules.CardId, "hand-closed"));
            AssertDurations(state.Player.Master, stun: 0, freeze: 0, seal: 0, closedDoor: 7);

            // 5. Normal Seal on enemyD at (4, 0) (owner turn-start countdown 2 -> 1 -> cleared)
            var enemyD = PlaceUnit(state, PlayerId.AI, new TileCoord(4, 0), "enemy-d", "Goblin", 10, 80);
            enemyD.EnterSealbound(2);
            AssertDurations(enemyD, stun: 0, freeze: 0, seal: 2, closedDoor: 0);

            // 6. Demon King revival pending must NOT display normal Seal duration
            var demonKing = PlaceUnit(state, PlayerId.Player, new TileCoord(4, 1), "dk-1", DemonKingRules.CardId, 33, 33);
            Assert.That(demonKing.TryEnterDemonKingRevivalSeal(PlayerId.Player, state.TurnNumber), Is.True);
            AssertDurations(demonKing, stun: 0, freeze: 0, seal: 0, closedDoor: 0);
            var dkTooltips = OccupantStatusTooltipCatalog.BuildAttached(null, demonKing, state);
            Assert.That(dkTooltips.Single().Title, Is.EqualTo("마왕 부활 대기"));
            Assert.That(dkTooltips.Any(t => t.Title.Contains("봉인")), Is.False);

            // End Player turn -> AI turn starts (Seal on AI unit decrements 2 -> 1; Stun/Freeze/ClosedDoor decrement by 1)
            flow.EndTurn();
            flow.ResolveTurnStart();
            AssertDurations(enemyA, stun: 1, freeze: 0, seal: 0, closedDoor: 0);
            AssertDurations(enemyB, stun: 0, freeze: 0, seal: 0, closedDoor: 0);
            AssertDurations(enemyC, stun: 0, freeze: 1, seal: 0, closedDoor: 0);
            AssertDurations(enemyD, stun: 0, freeze: 0, seal: 1, closedDoor: 0);
            AssertDurations(state.Player.Master, stun: 0, freeze: 0, seal: 0, closedDoor: 6);

            // End AI turn -> Player turn starts (Stun/Freeze clear; AI Seal stays 1 because it's Player's turn start!)
            flow.EndTurn();
            flow.ResolveTurnStart();
            AssertDurations(enemyA, stun: 0, freeze: 0, seal: 0, closedDoor: 0);
            AssertDurations(enemyC, stun: 0, freeze: 0, seal: 0, closedDoor: 0);
            AssertDurations(enemyD, stun: 0, freeze: 0, seal: 1, closedDoor: 0);
            AssertDurations(state.Player.Master, stun: 0, freeze: 0, seal: 0, closedDoor: 5);

            // Re-application & refresh: Stun 1 refreshed to Stun 2
            enemyA.ApplyStun(1);
            AssertDurations(enemyA, stun: 1, freeze: 0, seal: 0, closedDoor: 0);
            enemyA.ApplyStun(2);
            AssertDurations(enemyA, stun: 2, freeze: 0, seal: 0, closedDoor: 0);

            // BlueDragon at Player (4, 1) faces AI column 0 (enemyA at (0, 0)):
            // end-of-turn Ice Breath applies Freeze 2, then EndTurn decrements it to 1 for AI's turn.
            var blueDragon = PlaceUnit(state, PlayerId.Player, new TileCoord(4, 0), "bd-1", "BlueDragon", 40, 50);
            Assert.That(blueDragon.CardId, Is.EqualTo("BlueDragon"));
            flow.EndTurn();
            flow.ResolveTurnStart();
            // AI Seal now hits its 2nd AI turn start -> cleared
            AssertDurations(enemyD, stun: 0, freeze: 0, seal: 0, closedDoor: 0);
            AssertDurations(enemyA, stun: 1, freeze: 1, seal: 0, closedDoor: 0);

            // Frost on-hit Freeze: enemy attacks Frost and becomes frozen (2)
            var frost = PlaceUnit(state, PlayerId.Player, new TileCoord(2, 0), "frost-1", FrostRules.CardId, 10, 40);
            enemyD.HasSummoningSickness = false;
            enemyD.RemainingAttacksThisTurn = 1;
            flow.ExecuteCommand(PlayerId.AI, new AttackCommand(enemyD.Position, frost.Position));
            AssertDurations(enemyD, stun: 0, freeze: 2, seal: 0, closedDoor: 0);
        }

        [Test]
        public void HiddenEnemyAndPermanentStatuses_NeverLeakOrShowArbitraryDurations()
        {
            var state = CreateBareState();
            var hiddenEnemy = new UnitState("enemy-assassin", "Assassin", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 20, 30, true, false, 0, hasHiding: true);
            state.AIBoard.Place(hiddenEnemy.Position, hiddenEnemy);
            hiddenEnemy.ApplyStun(2);
            hiddenEnemy.ApplyFreeze(1);
            AssertDurations(hiddenEnemy, stun: 0, freeze: 0, seal: 0, closedDoor: 0);

            // Own hiding unit CAN see its own status duration
            var ownHidden = new UnitState("own-assassin", "Assassin", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 20, 30, true, false, 0, hasHiding: true);
            state.PlayerBoard.Place(ownHidden.Position, ownHidden);
            ownHidden.ApplyStun(2);
            AssertDurations(ownHidden, stun: 2, freeze: 0, seal: 0, closedDoor: 0);

            // Permanent / condition-based statuses show NO duration badges and NO turn numbers in tooltips
            var perm = new UnitState("perm-unit", "Phoenix", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 30, 30, true, false, 2, hasFlying: true, hasLifeSteal: true, hasBerserker: true, hasPiercing: true);
            state.PlayerBoard.Place(perm.Position, perm);
            perm.IsDrained = true;
            perm.ApplyErasure();
            perm.ApplyHuanShu();
            perm.AddInvincibleEffect(InvincibleDurationType.OwnerTurnOnly);
            perm.RestoreFallout(1, 0);
            AssertDurations(perm, stun: 0, freeze: 0, seal: 0, closedDoor: 0);
            var attached = OccupantStatusTooltipCatalog.BuildAttached(null, perm, state);
            foreach (var entry in attached)
            {
                Assert.That(entry.Title, Does.Not.Contain("남은").And.Not.Contain("turn left").And.Not.Contain("turns left"),
                    "Permanent/condition-based status must not have arbitrary duration numbers: " + entry.Title);
            }
        }

        [Test]
        public void LongPressTooltips_LocalizeKoreanAndEnglishSingularPluralWithoutDuplication()
        {
            var state = CreateBareState();
            var unit = PlaceUnit(state, PlayerId.Player, new TileCoord(0, 0), "u1", "Goblin", 10, 50);
            unit.ApplyStun(2);
            unit.ApplyFreeze(1);
            unit.EnterSealbound(2);
            state.Player.Master.StartClosedDoorTraining(1);

            // Korean
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            var koUnit = OccupantStatusTooltipCatalog.BuildAttached(null, unit, state);
            var koStun = koUnit.Single(e => e.Title == "스턴 (남은 2턴)");
            Assert.That(koStun.Description, Is.EqualTo("공격·반격·이동·액티브 불가"));
            var koFreeze = koUnit.Single(e => e.Title == "빙결 (남은 1턴)");
            Assert.That(koFreeze.Description, Is.EqualTo("공격·반격·액티브 발동·이동·전열 차단 불가"));
            var koSeal = koUnit.Single(e => e.Title == "봉인 (남은 2턴)");
            Assert.That(koSeal.Description, Is.EqualTo("봉인 중 행동·대상 지정·효과 발동이 불가능하고 피해를 받지 않는다."));
            var koMaster = OccupantStatusTooltipCatalog.BuildAttached(null, state.Player.Master, state);
            var koClosed = koMaster.Single(e => e.Title == "폐관수련 (남은 1턴)");
            Assert.That(koClosed.Description, Is.EqualTo("공격·반격·이동 불가, 내 턴 시작 시 기+2"));
            Assert.That(koClosed.Description, Does.Not.Contain("남은"));

            // English (singular & plural)
            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            var enUnit = OccupantStatusTooltipCatalog.BuildAttached(null, unit, state);
            Assert.That(enUnit.Single(e => e.Title == "Stun (2 turns left)").Description,
                Is.EqualTo("Cannot attack, counterattack, move, or use Active"));
            Assert.That(enUnit.Single(e => e.Title == "Frozen (1 turn left)").Description,
                Is.EqualTo("Cannot attack, counterattack, use Active, move, or block"));
            Assert.That(enUnit.Single(e => e.Title == "Sealed (2 turns left)").Description,
                Is.EqualTo("While sealed, cannot act, be targeted, trigger effects, or take damage."));
            var enMaster = OccupantStatusTooltipCatalog.BuildAttached(null, state.Player.Master, state);
            var enClosed = enMaster.Single(e => e.Title == "Closed-Door Training (1 turn left)");
            Assert.That(enClosed.Description, Is.EqualTo("Cannot attack, counterattack, or move; gain Qi +2 at start of your turn"));
            Assert.That(enClosed.Description, Does.Not.Contain("left"));

            // Plural Closed-Door + singular Seal
            state.Player.Master.StartClosedDoorTraining(3);
            unit.ResolveSealboundOwnerTurnStart(); // 2 -> 1
            Assert.That(OccupantStatusTooltipCatalog.BuildAttached(null, unit, state).Any(e => e.Title == "Sealed (1 turn left)"), Is.True);
            Assert.That(OccupantStatusTooltipCatalog.BuildAttached(null, state.Player.Master, state).Any(e => e.Title == "Closed-Door Training (3 turns left)"), Is.True);
        }

        [Test]
        public void OnlineProjectionAndReconnect_PreservesAllFourDurationsAndDemonKingDistinction()
        {
            var state = CreateBareState();
            var pUnit = PlaceUnit(state, PlayerId.Player, new TileCoord(0, 0), "p-u", "Goblin", 10, 50);
            pUnit.ApplyStun(2);
            pUnit.ApplyFreeze(1);
            var aUnit = PlaceUnit(state, PlayerId.AI, new TileCoord(1, 0), "a-u", "Goblin", 10, 50);
            aUnit.EnterSealbound(2);
            state.Player.Master.StartClosedDoorTraining(4);
            var dk = PlaceUnit(state, PlayerId.AI, new TileCoord(3, 1), "ai-dk", DemonKingRules.CardId, 33, 33);
            dk.TryEnterDemonKingRevivalSeal(PlayerId.Player, 2);

            var factory = new BattleStateViewFactory();
            var playerProjected = BattleStateViewProjector.CreateLocalPerspectiveState(factory.CreateForPlayer(state, "m1", PlayerId.Player));
            AssertDurations(playerProjected.PlayerBoard.GetOccupant(new TileCoord(0, 0)), stun: 2, freeze: 1, seal: 0, closedDoor: 0);
            AssertDurations(playerProjected.AIBoard.GetOccupant(new TileCoord(1, 0)), stun: 0, freeze: 0, seal: 2, closedDoor: 0);
            AssertDurations(playerProjected.Player.Master, stun: 0, freeze: 0, seal: 0, closedDoor: 4);
            AssertDurations(playerProjected.AIBoard.GetOccupant(new TileCoord(3, 1)), stun: 0, freeze: 0, seal: 0, closedDoor: 0);

            var aiProjected = BattleStateViewProjector.CreateLocalPerspectiveState(factory.CreateForPlayer(state, "m1", PlayerId.AI));
            AssertDurations(aiProjected.AIBoard.GetOccupant(new TileCoord(0, 0)), stun: 2, freeze: 1, seal: 0, closedDoor: 0);
            AssertDurations(aiProjected.PlayerBoard.GetOccupant(new TileCoord(1, 0)), stun: 0, freeze: 0, seal: 2, closedDoor: 0);
            AssertDurations(aiProjected.AI.Master, stun: 0, freeze: 0, seal: 0, closedDoor: 4);
            AssertDurations(aiProjected.PlayerBoard.GetOccupant(new TileCoord(3, 1)), stun: 0, freeze: 0, seal: 0, closedDoor: 0);
        }

        [TestCase("HolySword", "성검", "Holy Sword")]
        [TestCase("DemonicSword", "마검", "Demonic Sword")]
        [TestCase("Lightsaber", "광선검", "Lightsaber")]
        [TestCase("Necronomicon", "네크로노미콘", "Necronomicon")]
        public void WeaponTooltipName_ResolvesLocalizedKoreanAndEnglishEvenWithoutCardDefinitionResolver(
            string cardId, string expectedKo, string expectedEn)
        {
            var state = CreateBareState();
            var master = state.Player.Master;
            master.EquipWeapon(cardId, 25, 2, AttackType.Melee, DamageType.Physical);

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            var koEntries = OccupantStatusTooltipCatalog.BuildAttached(null, master, state, null);
            Assert.That(koEntries.Any(e => e.Title.Contains($"무기({expectedKo})")), Is.True,
                $"Expected localized Korean weapon name '{expectedKo}' without resolver, got: {string.Join(" | ", koEntries.Select(e => e.Title))}");

            var koNullResolver = OccupantStatusTooltipCatalog.BuildAttached(null, master, state, _ => null);
            Assert.That(koNullResolver.Any(e => e.Title.Contains($"무기({expectedKo})")), Is.True);

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            var enEntries = OccupantStatusTooltipCatalog.BuildAttached(null, master, state, null);
            Assert.That(enEntries.Any(e => e.Title.Contains($"Weapon ({expectedEn})")), Is.True,
                $"Expected localized English weapon name '{expectedEn}' without resolver, got: {string.Join(" | ", enEntries.Select(e => e.Title))}");
        }

        [UnityTest]
        public IEnumerator FreezeCrystalVfx_ClampsWithinNarrowTileAndClearsStatBar()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            using (var f = new StatBarFixture())
            {
                // Add a real TileBackground rect (116x116 simulating 4:3 narrow tile) to MasterView
                var tileBgGo = new GameObject("TileBackground", typeof(RectTransform), typeof(Image));
                tileBgGo.transform.SetParent(f.MasterView.transform, false);
                var tileBgRect = tileBgGo.GetComponent<RectTransform>();
                tileBgRect.sizeDelta = new Vector2(116f, 116f);
                f.MasterView.ApplyResponsiveTileLayout(Vector2.zero, new Vector2(116f, 116f));

                f.State.Player.Master.ApplyFreeze(2);
                f.Present();
                yield return PlayerLoopFrames.Next();
                yield return PlayerLoopFrames.Next();

                var visualRoot = GetField<RectTransform>(f.MasterView, "_occupantVisualRoot");
                var freezeTransform = visualRoot.Find("FreezeIceCrystal") as RectTransform;
                Assert.That(freezeTransform, Is.Not.Null, "FreezeIceCrystal should be created for frozen Master.");
                var freezeImg = freezeTransform.GetComponent<Image>();
                Assert.That(freezeImg.enabled, Is.True);

                // Compute visible crystal width inside visualRoot space using opaque bounds
                var freezeBoundsField = typeof(TileTextView).Assembly
                    .GetType("Project333.Runtime.Presentation.Battle.ActionDebuffStatusVfx", true)
                    .GetField("s_freezeBounds", BindingFlags.Static | BindingFlags.NonPublic);
                var opaque = (Rect)freezeBoundsField.GetValue(null);
                var visibleW = freezeTransform.rect.width * opaque.width;
                var visibleH = freezeTransform.rect.height * opaque.height;
                Assert.That(visibleW, Is.LessThanOrEqualTo(116f * 1.07f),
                    "Frozen crystal visible width must stay clamped near the narrow 116px tile width.");
                Assert.That(visibleH, Is.LessThanOrEqualTo(116f * 1.18f),
                    "Frozen crystal visible height must not explode to multiple tiles.");
            }
        }

        [UnityTest]
        public IEnumerator StatBarBadges_LayoutOrderingUnflippedAiLifecycleCachingAndTwoRowWorstCase()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            using (var f = new StatBarFixture())
            {
                // 1. Clean normal/empty tiles allocate ZERO status duration objects and stay cached on idle frames
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(f.PlayerView.VisibleStatusDurationCount, Is.Zero);
                Assert.That(GetProperty<bool>(f.PlayerView, "HasAllocatedStatusDurationObjects"), Is.False, "No status objects allocated on normal tiles.");
                Assert.That(GetProperty<bool>(f.EmptyView, "HasAllocatedStatusDurationObjects"), Is.False, "No status objects allocated on empty tiles.");
                var idleLayoutsBefore = GetProperty<int>(f.PlayerView, "StatBarLayoutCount");
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(GetProperty<int>(f.PlayerView, "StatBarLayoutCount"), Is.EqualTo(idleLayoutsBefore), "Unchanged frame triggers 0 layout rebuilds.");

                // 2. Simultaneous Stun(1) + Freeze(2) on Player unit, Seal(2) on AI unit
                f.PlayerUnit.ApplyStun(1);
                f.PlayerUnit.ApplyFreeze(2);
                f.AiUnit.EnterSealbound(2);
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(GetProperty<int>(f.PlayerView, "StatBarLayoutCount"), Is.GreaterThan(idleLayoutsBefore), "Status change invalidates stat bar cache even when ATK/HP are unchanged.");
                Assert.That(f.PlayerView.VisibleStatusDurationCount, Is.EqualTo(2));
                Assert.That(f.PlayerView.TryGetVisibleStatusDuration(StatusDurationKind.Stun, out var stunVal, out var stunIcon, out var stunDigit), Is.True);
                Assert.That(f.PlayerView.TryGetVisibleStatusDuration(StatusDurationKind.Freeze, out var freezeVal, out var freezeIcon, out var freezeDigit), Is.True);
                Assert.That(stunVal, Is.EqualTo(1));
                Assert.That(stunDigit.text, Is.EqualTo("1"));
                Assert.That(freezeVal, Is.EqualTo(2));
                Assert.That(freezeDigit.text, Is.EqualTo("2"));
                Assert.That(stunIcon.GetComponent<Image>().raycastTarget, Is.False);
                Assert.That(stunDigit.raycastTarget, Is.False);
                Assert.That((stunIcon.gameObject.hideFlags & HideFlags.DontSave) != 0, Is.True);
                Assert.That(stunDigit.color, Is.EqualTo(Color.white));
                AssertStatusBadgesInsideAndRightOfHp(f.PlayerView);

                // AI side: NOT horizontally mirrored, still strictly right of HP
                Assert.That(f.AiView.VisibleStatusDurationCount, Is.EqualTo(1));
                Assert.That(f.AiView.TryGetVisibleStatusDuration(StatusDurationKind.Seal, out var sealVal, out var sealIcon, out var sealDigit), Is.True);
                Assert.That(sealVal, Is.EqualTo(2));
                Assert.That(sealDigit.text, Is.EqualTo("2"));
                Assert.That(sealIcon.lossyScale.x, Is.GreaterThan(0f), "AI status icon must not be mirrored.");
                Assert.That(sealDigit.rectTransform.lossyScale.x, Is.GreaterThan(0f), "AI status digit must not be mirrored.");
                Assert.That(sealIcon.GetComponent<Image>().color, Is.EqualTo(Color.white), "Seal icon keeps vivid purple color even when stat bar is dimmed.");
                AssertStatusBadgesInsideAndRightOfHp(f.AiView);

                // Verify stat color regression (#13): damaged HP stays orange/red alongside status badges
                f.PlayerUnit.CurrentHp = 10; // 10/50 = 20% -> critical red
                f.PlayerUnit.IncreaseBaseAttack(5); // buffed green
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(GetField<TMP_Text>(f.PlayerView, "_occupantStatHpText").color, Is.EqualTo(TileTextView.StatHpCriticalTextColor));
                Assert.That(GetField<TMP_Text>(f.PlayerView, "_occupantStatAttackText").color, Is.EqualTo(TileTextView.StatAttackBuffedTextColor));

                // 3. Countdown without ATK/HP change triggers layout update & removes cleared status immediately
                var countBeforeDecrement = GetProperty<int>(f.PlayerView, "StatBarLayoutCount");
                f.PlayerUnit.ResolveActionDebuffsTurnEnd(); // Stun 1->0, Freeze 2->1
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(GetProperty<int>(f.PlayerView, "StatBarLayoutCount"), Is.GreaterThan(countBeforeDecrement));
                Assert.That(f.PlayerView.VisibleStatusDurationCount, Is.EqualTo(1));
                Assert.That(f.PlayerView.TryGetVisibleStatusDuration(StatusDurationKind.Stun, out _, out _, out _), Is.False);
                Assert.That(f.PlayerView.TryGetVisibleStatusDuration(StatusDurationKind.Freeze, out freezeVal, out _, out freezeDigit), Is.True);
                Assert.That(freezeVal, Is.EqualTo(1));
                Assert.That(freezeDigit.text, Is.EqualTo("1"));

                // 4. Move / Swap / Replace / Death leaves ZERO stale status badges on vacated or replaced tiles
                var emptyCoord = new TileCoord(1, 0);
                f.State.PlayerBoard.Remove(f.PlayerUnit.Position);
                f.PlayerUnit.Position = emptyCoord;
                f.State.PlayerBoard.Place(emptyCoord, f.PlayerUnit);
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(f.PlayerView.VisibleStatusDurationCount, Is.Zero, "Old tile clears status badges after move.");
                Assert.That(f.EmptyView.VisibleStatusDurationCount, Is.EqualTo(1), "Destination tile displays moved occupant's Freeze badge.");

                // Replace tile (0,0) with a brand-new clean unit -> zero stale icons
                var freshUnit = new UnitState("fresh-u", "Archer", PlayerId.Player, new TileCoord(0, 0),
                    AttackType.Ranged, 15, 40, true, false, 0) { HasSummoningSickness = false };
                f.State.PlayerBoard.Place(freshUnit.Position, freshUnit);
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(f.PlayerView.VisibleStatusDurationCount, Is.Zero);
                Assert.That(GetField<TMP_Text>(f.PlayerView, "_occupantStatHpText").color, Is.EqualTo(Color.white));

                // Swap: swap (0,0) clean Archer with (1,0) Frozen Goblin -> badge follows RuntimeId, zero stale badge
                f.State.PlayerBoard.Remove(freshUnit.Position);
                f.State.PlayerBoard.Remove(f.PlayerUnit.Position);
                freshUnit.Position = new TileCoord(1, 0);
                f.PlayerUnit.Position = new TileCoord(0, 0);
                f.State.PlayerBoard.Place(freshUnit.Position, freshUnit);
                f.State.PlayerBoard.Place(f.PlayerUnit.Position, f.PlayerUnit);
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(f.PlayerView.VisibleStatusDurationCount, Is.EqualTo(1), "Swapped-in Frozen unit carries Freeze badge.");
                Assert.That(f.EmptyView.VisibleStatusDurationCount, Is.Zero, "Swapped-in clean unit has zero stale badges.");

                // Swap back to (1,0) for death/revive check
                f.State.PlayerBoard.Remove(freshUnit.Position);
                f.State.PlayerBoard.Remove(f.PlayerUnit.Position);
                f.PlayerUnit.Position = new TileCoord(1, 0);
                f.State.PlayerBoard.Place(f.PlayerUnit.Position, f.PlayerUnit);
                f.Present();
                yield return PlayerLoopFrames.Next();

                // Verify forced attack-ready dot coexistence: no overlap between status badges and green dot
                var dotImg = GetField<Image>(f.EmptyView, "_attackReadyIndicator");
                var applyLayoutMethod = typeof(TileTextView).GetMethod(
                    "ApplyStatBarLayout",
                    BindingFlags.Instance | BindingFlags.NonPublic,
                    null,
                    new[] { typeof(Color), typeof(bool) },
                    null);
                applyLayoutMethod.Invoke(f.EmptyView, new object[] { Color.black, true });
                dotImg.gameObject.SetActive(true);
                Assert.That(f.EmptyView.TryGetVisibleStatusDuration(StatusDurationKind.Freeze, out _, out _, out var freezeDigitCoexist), Is.True);
                var dotBar = GetField<RectTransform>(f.EmptyView, "_occupantStatRoot");
                var dotLeftInBar = dotBar.sizeDelta.x * 0.5f + dotImg.rectTransform.anchoredPosition.x - dotImg.rectTransform.sizeDelta.x * 0.5f;
                Assert.That(Right(freezeDigitCoexist.rectTransform), Is.LessThanOrEqualTo(dotLeftInBar + 0.01f),
                    "Status badge must never overlap the attack-ready green dot when both are shown.");
                dotImg.gameObject.SetActive(false);

                // Death clears badges on (1,0)
                f.PlayerUnit.CurrentHp = 0;
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(f.EmptyView.VisibleStatusDurationCount, Is.Zero);

                // Revive in place with cleared debuffs stays clean
                f.PlayerUnit.CurrentHp = 25;
                f.PlayerUnit.ClearActionDebuffs();
                f.PlayerUnit.RestoreReviveUsage(true);
                f.Present();
                yield return PlayerLoopFrames.Next();
                Assert.That(f.EmptyView.VisibleStatusDurationCount, Is.Zero);

                // 5. Extreme worst-case Master on narrow 4:3 tile width (116px):
                // Weapon durability 3 + 3-digit ATK 125 + 3-digit HP 333 + Phys+Mag shields + Stun 2 + Freeze 1 + Closed-Door 2
                f.MasterView.ApplyResponsiveTileLayout(Vector2.zero, new Vector2(116f, 116f));
                var master = f.State.Player.Master;
                master.IncreaseBaseAttack(92); // 3 + 92 + 30 weapon = 125
                master.IncreasePhysicalDefense(10);
                master.IncreaseMagicDefense(10);
                master.EquipWeapon("HolySword", 30, 3, AttackType.Melee, DamageType.Fixed);
                master.ApplyStun(2);
                master.ApplyFreeze(1);
                master.StartClosedDoorTraining(2);
                f.Present();
                yield return PlayerLoopFrames.Next();

                var masterBar = GetField<RectTransform>(f.MasterView, "_occupantStatRoot");
                Assert.That(masterBar.sizeDelta.x, Is.LessThanOrEqualTo(116.01f), "Stat bar must never invade adjacent tiles.");
                Assert.That(f.MasterView.VisibleStatusDurationCount, Is.EqualTo(3));
                Assert.That(f.MasterView.IsStatusDurationTwoRowLayout, Is.True, "Crowded worst-case Master uses compact 2-row right-side status cluster.");
                Assert.That(f.MasterView.IsWeaponDurabilityVisible, Is.True);
                Assert.That(f.MasterView.IsPhysicalDefenseIconVisible && f.MasterView.IsMagicDefenseIconVisible, Is.True);
                AssertStatusBadgesInsideAndRightOfHp(f.MasterView);
                var hpRect = GetField<TMP_Text>(f.MasterView, "_occupantStatHpText").rectTransform;
                Assert.That(hpRect.localScale.x, Is.GreaterThanOrEqualTo(0.50f), "Main ATK/HP numbers stay readable in 2-row fallback.");

                // 6. Live language switching while long-press card preview is open updates duration tooltips
                f.MasterView.TryShowCurrentCardPreview();
                yield return PlayerLoopFrames.Next();
                var attachedPanels = GetStaticField<IList>(typeof(TileTextView), "PreviewAttachedPanels");
                Assert.That(HasVisiblePanelTitle(attachedPanels, "스턴 (남은 2턴)"), Is.True);
                Assert.That(HasVisiblePanelTitle(attachedPanels, "빙결 (남은 1턴)"), Is.True);
                Assert.That(HasVisiblePanelTitle(attachedPanels, "폐관수련 (남은 2턴)"), Is.True);

                After333Localization.SetLanguage(GameLanguage.English, persist: false);
                yield return PlayerLoopFrames.Next();
                Assert.That(HasVisiblePanelTitle(attachedPanels, "Stun (2 turns left)"), Is.True);
                Assert.That(HasVisiblePanelTitle(attachedPanels, "Frozen (1 turn left)"), Is.True);
                Assert.That(HasVisiblePanelTitle(attachedPanels, "Closed-Door Training (2 turns left)"), Is.True);
                f.MasterView.HideCurrentCardPreview();
            }
        }

        private static bool HasVisiblePanelTitle(IList panels, string expectedTitle)
        {
            if (panels == null) return false;
            foreach (var panel in panels)
            {
                if (panel == null) continue;
                var root = (RectTransform)panel.GetType().GetProperty("Root").GetValue(panel);
                var title = (TMP_Text)panel.GetType().GetProperty("Title").GetValue(panel);
                if (root != null && root.gameObject.activeInHierarchy && title != null && title.text == expectedTitle)
                {
                    return true;
                }
            }

            return false;
        }

        private static void AssertStatusBadgesInsideAndRightOfHp(TileTextView view)
        {
            var bar = GetField<RectTransform>(view, "_occupantStatRoot");
            var hpText = GetField<TMP_Text>(view, "_occupantStatHpText").rectTransform;
            var hpRight = Right(hpText);
            var barHalfW = bar.sizeDelta.x * 0.5f + 0.25f;
            var barHalfH = bar.sizeDelta.y * 0.5f + 0.5f;

            var kinds = new[]
            {
                StatusDurationKind.Stun,
                StatusDurationKind.Freeze,
                StatusDurationKind.Seal,
                StatusDurationKind.ClosedDoorTraining,
            };

            RectTransform prevIcon = null;
            RectTransform prevDigit = null;
            foreach (var kind in kinds)
            {
                if (!view.TryGetVisibleStatusDuration(kind, out _, out var icon, out var digitText))
                {
                    continue;
                }

                var digit = digitText.rectTransform;
                Assert.That(icon.parent, Is.SameAs(bar));
                Assert.That(digit.parent, Is.SameAs(bar));
                Assert.That(Left(icon), Is.GreaterThanOrEqualTo(hpRight - 0.1f), kind + " icon must sit right of HP");
                Assert.That(Left(digit), Is.GreaterThanOrEqualTo(Right(icon) - 0.1f), kind + " digit must sit right of its icon");
                Assert.That(Right(digit), Is.LessThanOrEqualTo(barHalfW), kind + " digit inside stat bar width");
                Assert.That(Mathf.Abs(icon.anchoredPosition.y) + icon.sizeDelta.y * icon.localScale.y * 0.5f,
                    Is.LessThanOrEqualTo(barHalfH), kind + " icon inside stat bar height");

                if (!view.IsStatusDurationTwoRowLayout && prevDigit != null)
                {
                    Assert.That(Left(icon), Is.GreaterThanOrEqualTo(Right(prevDigit) - 0.1f),
                        "Single-row badges must not overlap horizontally.");
                }

                prevIcon = icon;
                prevDigit = digit;
            }

            Assert.That(prevIcon, Is.Not.Null);
        }

        private static float Left(RectTransform rect) => rect.anchoredPosition.x - rect.sizeDelta.x * rect.localScale.x * 0.5f;
        private static float Right(RectTransform rect) => rect.anchoredPosition.x + rect.sizeDelta.x * rect.localScale.x * 0.5f;

        private static Color AverageOpaqueColor(Texture2D tex)
        {
            var r = 0f; var g = 0f; var b = 0f; var n = 0;
            for (var y = 0; y < tex.height; y++)
            for (var x = 0; x < tex.width; x++)
            {
                var c = tex.GetPixel(x, y);
                if (c.a < 0.5f) continue;
                r += c.r; g += c.g; b += c.b; n++;
            }
            return n == 0 ? Color.clear : new Color(r / n, g / n, b / n, 1f);
        }

        private static void AssertDurations(OccupantState occupant, int stun, int freeze, int seal, int closedDoor)
        {
            TileTextView.ResolveDisplayedStatusDurations(occupant, out var s, out var f, out var se, out var cd);
            Assert.That(s, Is.EqualTo(stun), "stun");
            Assert.That(f, Is.EqualTo(freeze), "freeze");
            Assert.That(se, Is.EqualTo(seal), "seal");
            Assert.That(cd, Is.EqualTo(closedDoor), "closedDoor");
        }

        private static BattleFlowController CreateFlow(out BattleState state)
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath)).CreateProvider();
            var flow = new BattleFlowController(
                new BattleSetupService(),
                new MulliganService(),
                new TurnStartService(),
                new BattleCommandProcessor(
                    new PlayCardService(provider),
                    new SpellService(provider),
                    new MoveService(),
                    new AttackService(new TargetingService()),
                    new EndTurnService()));
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            state = flow.StartBattle(new BattleSetupRequest(deck, deck, PlayerId.Player));
            flow.PassMulligan(PlayerId.Player);
            if (state.Phase == PhaseType.Mulligan) flow.PassMulligan(PlayerId.AI);
            if (state.Phase == PhaseType.TurnStart) flow.ResolveTurnStart();
            return flow;
        }

        private static BattleState CreateBareState()
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(3, PlayerId.Player, PhaseType.Main);
            return state;
        }

        private static UnitState PlaceUnit(BattleState state, PlayerId owner, TileCoord coord, string runtimeId, string cardId, int atk, int hp)
        {
            var unit = new UnitState(runtimeId, cardId, owner, coord, AttackType.Melee, atk, hp, true, false, 0)
            {
                HasSummoningSickness = false,
                RemainingAttacksThisTurn = 1,
            };
            state.GetBoard(owner).Place(coord, unit);
            return unit;
        }

        private sealed class StatBarFixture : IDisposable
        {
            internal readonly BattleState State;
            internal readonly UnitState PlayerUnit;
            internal readonly UnitState AiUnit;
            internal readonly BoardPresenter Board;
            internal readonly TileTextView PlayerView;
            internal readonly TileTextView EmptyView;
            internal readonly TileTextView MasterView;
            internal readonly TileTextView AiView;
            private readonly GameObject _root;

            internal StatBarFixture()
            {
                State = CreateBareState();
                PlayerUnit = PlaceUnit(State, PlayerId.Player, new TileCoord(0, 0), "p-unit", "Goblin", 20, 50);
                AiUnit = PlaceUnit(State, PlayerId.AI, new TileCoord(0, 0), "ai-unit", "Goblin", 20, 50);

                _root = new GameObject("StatusDurationFixture");
                _root.SetActive(false);
                var canvasGo = new GameObject("RootCanvas", typeof(RectTransform), typeof(Canvas));
                canvasGo.transform.SetParent(_root.transform, false);
                canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

                var ownRoot = new GameObject("PlayerBoardRoot", typeof(RectTransform));
                ownRoot.transform.SetParent(canvasGo.transform, false);
                var enemyRoot = new GameObject("AIBoardRoot", typeof(RectTransform));
                enemyRoot.transform.SetParent(canvasGo.transform, false);

                for (var i = 0; i < BoardPresenterLayout.TilesPerSide; i++)
                {
                    var c = BoardPresenterLayout.GetCoordForIndex(i);
                    var pView = CreateTile(ownRoot.transform, PlayerId.Player, c.Column, c.Row);
                    if (c.Column == 0 && c.Row == 0) PlayerView = pView;
                    else if (c.Column == 1 && c.Row == 0) EmptyView = pView;
                    else if (c.Column == 2 && c.Row == 1) MasterView = pView;

                    var aView = CreateTile(enemyRoot.transform, PlayerId.AI, c.Column, c.Row);
                    if (c.Column == 0 && c.Row == 0) AiView = aView;
                }

                Board = _root.AddComponent<BoardPresenter>();
                SetField(Board, "_playerBoardRoot", ownRoot.transform);
                SetField(Board, "_aiBoardRoot", enemyRoot.transform);
                SetField(Board, "_useResponsiveLayout", false);
                _root.SetActive(true);
                Board.RebuildTileRegistry();
            }

            private static TileTextView CreateTile(Transform parent, PlayerId owner, int col, int row)
            {
                var shell = new GameObject($"Tile_{owner}_{col}_{row}", typeof(RectTransform));
                shell.transform.SetParent(parent, false);
                var tile = shell.AddComponent<TileView>();
                tile.Configure(owner, col, row);
                var view = shell.AddComponent<TileTextView>();
                var text = new GameObject("TileText", typeof(RectTransform), typeof(TextMeshProUGUI));
                text.transform.SetParent(shell.transform, false);
                SetField(view, "_tileView", tile);
                SetField(view, "_text", text.GetComponent<TMP_Text>());
                SetField(view, "_showHuanShuStatusIcon", false);
                var changed = (TileView.TileChangedEvent)typeof(TileView)
                    .GetField("_onTileChanged", BindingFlags.NonPublic | BindingFlags.Instance)
                    .GetValue(tile);
                changed.AddListener(view.SetTile);
                return view;
            }

            internal void Present() => Board.Present(State);
            public void Dispose() => Object.DestroyImmediate(_root);
        }

        private static T GetField<T>(object instance, string name) =>
            (T)instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance);

        private static T GetProperty<T>(object instance, string name) =>
            (T)instance.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(instance);

        private static T GetStaticField<T>(Type type, string name) =>
            (T)type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

        private static void SetField(object instance, string name, object value) =>
            instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
    }
}
