using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Gateways;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Localization;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    public sealed class RelicCollectorTests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/RelicCollector.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private const string BoardVisualAssetPath = "Assets/Project333/Resources/Project333/BoardVisuals/RelicCollector.asset";

        [TearDown]
        public void TearDown()
        {
            After333Localization.ResetForTests(GameLanguage.Korean);
        }

        [Test]
        public void RelicCollector_JsonValidatorUpgradeRaceAndLocalization_MatchConfirmedSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == RelicCollectorRules.CardId);
            var provider = database.CreateProvider();
            var unit = (UnitCardDefinition)provider.GetRequired(RelicCollectorRules.CardId);

            Assert.That(unit.DisplayName, Is.EqualTo("유물 수집가"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Unit));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Rare));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Neutral));
            Assert.That(record.ChargeTileFootprint, Is.EqualTo(ChargeTileFootprint.OneByOne));
            Assert.That(unit.Cost.Gold, Is.EqualTo(6));
            Assert.That(unit.Cost.Mana + unit.Cost.Qi + unit.Cost.Power, Is.EqualTo(0));
            Assert.That(unit.Attack, Is.EqualTo(25));
            Assert.That(unit.Health, Is.EqualTo(40));
            Assert.That(unit.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(unit.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(unit.PhysicalDefense, Is.EqualTo(0));
            Assert.That(unit.MagicDefense, Is.EqualTo(0));
            Assert.That(unit.CanMove, Is.True);
            Assert.That(unit.HasRush, Is.True);
            Assert.That(unit.Races, Is.EqualTo(new[] { UnitRace.Human }));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(DeployRules.GetEffectKind(RelicCollectorRules.CardId), Is.EqualTo(DeployEffectKind.StealOpponentWeapon));
            Assert.That(DeployRules.RequiresTargetSelection(RelicCollectorRules.CardId), Is.False);

            // Standard cumulative upgrade Lv.1/2/3: +1/+2/+3 -> Lv.3 31/46
            Assert.That(CardUpgradeRules.IsCardUpgradeable(unit), Is.True);
            Assert.That(CardLevelStatRules.ApplyAttackBonus(RelicCollectorRules.CardId, 25, 1), Is.EqualTo(26));
            Assert.That(CardLevelStatRules.ApplyHpBonus(RelicCollectorRules.CardId, 40, 1), Is.EqualTo(41));
            Assert.That(CardLevelStatRules.ApplyAttackBonus(RelicCollectorRules.CardId, 25, 2), Is.EqualTo(28));
            Assert.That(CardLevelStatRules.ApplyHpBonus(RelicCollectorRules.CardId, 40, 2), Is.EqualTo(43));
            Assert.That(CardLevelStatRules.ApplyAttackBonus(RelicCollectorRules.CardId, 25, 3), Is.EqualTo(31));
            Assert.That(CardLevelStatRules.ApplyHpBonus(RelicCollectorRules.CardId, 40, 3), Is.EqualTo(46));

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.That(After333Localization.ResolveUiCardName(RelicCollectorRules.CardId, null), Is.EqualTo("유물 수집가"));
            Assert.That(After333Localization.TryGetLocalizedCardEffectPlainText(RelicCollectorRules.CardId, GameLanguage.Korean, out var koEffect), Is.True);
            Assert.That(koEffect, Does.Contain("속공"));
            Assert.That(koEffect, Does.Contain("출정: 상대 마스터가 장착한 무기를 가져와 내 마스터에게 장착한다."));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(After333Localization.ResolveUiCardName(RelicCollectorRules.CardId, null), Is.EqualTo("Relic Collector"));
            Assert.That(After333Localization.TryGetLocalizedCardEffectPlainText(RelicCollectorRules.CardId, GameLanguage.English, out var enEffect), Is.True);
            Assert.That(enEffect, Does.Contain("Rush"));
            Assert.That(enEffect, Does.Contain("Deploy: Steal the opponent Master's equipped weapon and equip it to your Master."));
        }

        [Test]
        public void RelicCollector_NativeAssetCatalogArtworkBoardVisualAndBodyBounds_AreComplete()
        {
            var cardAsset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(CardAssetPath);
            Assert.That(cardAsset, Is.Not.Null);
            Assert.That(cardAsset.CardId, Is.EqualTo(RelicCollectorRules.CardId));
            var def = (UnitCardDefinition)cardAsset.ToDefinition();
            Assert.That(def.DisplayName, Is.EqualTo("유물 수집가"));
            Assert.That(def.Cost.Gold, Is.EqualTo(6));
            Assert.That(def.Attack, Is.EqualTo(25));
            Assert.That(def.Health, Is.EqualTo(40));
            Assert.That(def.HasRush, Is.True);
            Assert.That(def.Races, Is.EqualTo(new[] { UnitRace.Human }));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == RelicCollectorRules.CardId), Is.True);

            var art = Resources.Load<Sprite>("Project333/CardArtwork/RelicCollector");
            Assert.That(art, Is.Not.Null);

            var boardVisual = AssetDatabase.LoadAssetAtPath<CardBoardVisualAsset>(BoardVisualAssetPath);
            Assert.That(boardVisual, Is.Not.Null);
            Assert.That(boardVisual.BoardSprite, Is.Not.Null);
            Assert.That(boardVisual.BoardAnimatorController, Is.Not.Null);
            Assert.That(boardVisual.BoardAnimatorController.name, Is.EqualTo("RelicCollector"));

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Unit/RelicCollector/RelicCollector.controller");
            Assert.That(controller, Is.Not.Null);
            Assert.That(boardVisual.BoardAnimatorController, Is.SameAs(controller));
            var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToDictionary(s => s.name);
            foreach (var stateName in new[] { "Idle", "Run", "Attack", "BeAttacked", "Death" })
            {
                Assert.That(states.ContainsKey(stateName), Is.True, $"Missing state '{stateName}'");
                var clip = states[stateName].motion as AnimationClip;
                Assert.That(clip, Is.Not.Null, $"Missing clip for '{stateName}'");
                Assert.That(clip.isLooping, Is.EqualTo(stateName == "Idle" || stateName == "Run"), $"Loop mismatch for '{stateName}'");
            }
        }

        [Test]
        public void RelicCollector_StealsWeaponPreservingExactDurabilityUpgradedAttackAndFlags()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var state = CreateBattleState(playerGold: 10);
            var processor = CreateProcessor(provider);

            // Opponent has an upgraded HolySword (Lv.3 ATK 39, 3 max dur) that already attacked once -> 2/3 left.
            state.AI.Master.EquipWeapon(
                HolySwordRules.CardId,
                attackBonus: 39,
                durability: 3,
                attackType: AttackType.Melee,
                damageType: DamageType.Fixed,
                sciencePowerUpkeep: 0,
                grantsLifeSteal: false,
                grantsPurify: true);
            state.AI.Master.TryConsumeWeaponDurability(out _);
            Assert.That(state.AI.Master.EquippedWeaponDurability, Is.EqualTo(2));
            Assert.That(state.AI.Master.EquippedWeaponMaxDurability, Is.EqualTo(3));

            var card = state.Player.Hand.Add(RelicCollectorRules.CardId);
            processor.Execute(state, PlayerId.Player, new PlayUnitCardCommand(
                RelicCollectorRules.CardId,
                new TileCoord(0, 0),
                card.RuntimeId));

            // Summoned unit has Rush (can attack immediately on summon turn).
            var summoned = state.PlayerBoard.GetOccupant(new TileCoord(0, 0));
            Assert.That(summoned, Is.Not.Null);
            Assert.That(summoned.HasSummoningSickness, Is.False);

            // Opponent Master loses weapon and restores original melee/physical stats.
            Assert.That(state.AI.Master.HasEquippedWeapon, Is.False);
            Assert.That(state.AI.Master.Attack, Is.EqualTo(3));
            Assert.That(state.AI.Master.DamageType, Is.EqualTo(DamageType.Physical));

            // Player Master receives exact stolen weapon: ATK +39, durability 2/3, Fixed damage, Purify.
            Assert.That(state.Player.Master.HasEquippedWeapon, Is.True);
            Assert.That(state.Player.Master.EquippedWeaponCardId, Is.EqualTo(HolySwordRules.CardId));
            Assert.That(state.Player.Master.EquippedWeaponAttackBonus, Is.EqualTo(39));
            Assert.That(state.Player.Master.Attack, Is.EqualTo(42));
            Assert.That(state.Player.Master.EquippedWeaponDurability, Is.EqualTo(2));
            Assert.That(state.Player.Master.EquippedWeaponMaxDurability, Is.EqualTo(3));
            Assert.That(state.Player.Master.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(state.Player.Master.DamageType, Is.EqualTo(DamageType.Fixed));
            Assert.That(state.Player.Master.HasWeaponPurify, Is.True);

            // WeaponEvents: Stolen on AI (NOT Broken on AI!), Equipped on Player.
            Assert.That(state.WeaponEvents.Any(e => e.Kind == BattleWeaponEventKind.Stolen && e.OwnerId == PlayerId.AI), Is.True);
            Assert.That(state.WeaponEvents.Any(e => e.Kind == BattleWeaponEventKind.Broken && e.OwnerId == PlayerId.AI), Is.False);
            Assert.That(state.WeaponEvents.Any(e => e.Kind == BattleWeaponEventKind.Equipped && e.OwnerId == PlayerId.Player && e.Durability == 2 && e.MaxDurability == 3), Is.True);
        }

        [Test]
        public void RelicCollector_StealingNecronomiconDoesNotRetriggerDeployAndReplacesOwnWeapon()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var state = CreateBattleState(playerGold: 10);
            var processor = CreateProcessor(provider);

            // Friendly Goblin on board (eligible Revive target if Necronomicon deploy wrongly fired).
            var goblin = new UnitState("friendly-goblin", "Goblin", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 10, 10, true, false, 0);
            state.PlayerBoard.Place(goblin.Position, goblin);

            // Player Master already has Lightsaber; Opponent Master has Necronomicon (dur 2, Ranged Magic).
            state.Player.Master.EquipWeapon(LightsaberRules.CardId, 25, 2, AttackType.Melee, DamageType.Physical, sciencePowerUpkeep: 1);
            state.AI.Master.EquipWeapon(NecronomiconRules.CardId, 24, 2, AttackType.Ranged, DamageType.Magic);

            var card = state.Player.Hand.Add(RelicCollectorRules.CardId);
            processor.Execute(state, PlayerId.Player, new PlayUnitCardCommand(
                RelicCollectorRules.CardId,
                new TileCoord(0, 0),
                card.RuntimeId));

            // Player's Lightsaber broke (replaced), Necronomicon equipped, Goblin did NOT gain Revive.
            Assert.That(state.Player.Master.EquippedWeaponCardId, Is.EqualTo(NecronomiconRules.CardId));
            Assert.That(state.Player.Master.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(state.Player.Master.DamageType, Is.EqualTo(DamageType.Magic));
            Assert.That(state.AI.Master.HasEquippedWeapon, Is.False);
            Assert.That(goblin.HasGrantedRevive, Is.False);

            Assert.That(state.WeaponEvents.Any(e => e.Kind == BattleWeaponEventKind.Stolen && e.OwnerId == PlayerId.AI), Is.True);
            Assert.That(state.WeaponEvents.Any(e => e.Kind == BattleWeaponEventKind.Broken && e.OwnerId == PlayerId.Player && e.CardId == LightsaberRules.CardId && e.WasReplaced), Is.True);
            Assert.That(state.WeaponEvents.Any(e => e.Kind == BattleWeaponEventKind.Equipped && e.OwnerId == PlayerId.Player && e.CardId == NecronomiconRules.CardId && e.WasReplaced), Is.True);
        }

        [Test]
        public void RelicCollector_WhenOpponentHasNoWeapon_SummonsNormallyWithoutError()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var state = CreateBattleState(playerGold: 10);
            var processor = CreateProcessor(provider);

            state.Player.Master.EquipWeapon(LightsaberRules.CardId, 25, 2, AttackType.Melee, DamageType.Physical, sciencePowerUpkeep: 1);
            var card = state.Player.Hand.Add(RelicCollectorRules.CardId);
            processor.Execute(state, PlayerId.Player, new PlayUnitCardCommand(
                RelicCollectorRules.CardId,
                new TileCoord(0, 0),
                card.RuntimeId));

            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(0, 0)), Is.Not.Null);
            // Own weapon stays intact when opponent had nothing to steal.
            Assert.That(state.Player.Master.EquippedWeaponCardId, Is.EqualTo(LightsaberRules.CardId));
            Assert.That(state.WeaponEvents.Count, Is.EqualTo(0));
        }

        [Test]
        public void RelicCollector_StealsBeforeSummonTrapResolves()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var state = CreateBattleState(playerGold: 10);
            var processor = CreateProcessor(provider);

            // Opponent has DemonicSword and an armed SummonTrap (4-3 runs AFTER Deploy 4-2).
            state.AI.Master.EquipWeapon(DemonicSwordRules.CardId, 44, 1, AttackType.Melee, DamageType.Physical, grantsLifeSteal: true);
            state.AI.Resources.Add(new ResourceSet(gold: 5, mana: 0, qi: 0, power: 0));
            state.SetActivePlayer(PlayerId.AI);
            var trapCard = state.AI.Hand.Add(SummonTrapCardRules.CardId);
            new TrapService(provider).Install(state, PlayerId.AI, SummonTrapCardRules.CardId, trapCard.RuntimeId);
            state.ClearTrapEvents();
            state.SetActivePlayer(PlayerId.Player);

            var card = state.Player.Hand.Add(RelicCollectorRules.CardId);
            processor.Execute(state, PlayerId.Player, new PlayUnitCardCommand(
                RelicCollectorRules.CardId,
                new TileCoord(0, 0),
                card.RuntimeId));

            // Deploy (4-2) stole DemonicSword, then SummonTrap (4-3) dealt 20 damage (40 -> 20 HP).
            var summoned = state.PlayerBoard.GetOccupant(new TileCoord(0, 0));
            Assert.That(summoned, Is.Not.Null);
            Assert.That(summoned.CurrentHp, Is.EqualTo(20));
            Assert.That(state.AI.Master.HasEquippedWeapon, Is.False);
            Assert.That(state.Player.Master.EquippedWeaponCardId, Is.EqualTo(DemonicSwordRules.CardId));
            Assert.That(state.Player.Master.HasWeaponLifeSteal, Is.True);
        }

        [Test]
        public void WeaponStealVfxAndWeaponBreakVfx_CoordinateOnStealAndReplacement()
        {
            using var f = new VfxFixture();
            // Case 1: Opponent has HolySword, Player has no weapon -> Steal VFX plays AI->Player, NO Break VFX on either side!
            f.State.AI.Master.EquipWeapon(HolySwordRules.CardId, 33, 3, AttackType.Melee, DamageType.Fixed, grantsPurify: true);
            f.PresentBoard();
            Assert.That(f.BreakVfx.Observe(f.State, f.Board), Is.False);
            Assert.That(f.StealVfx.Observe(f.State, f.Board), Is.False);

            var card1 = f.State.Player.Hand.Add(RelicCollectorRules.CardId);
            f.State.Player.Resources.Add(new ResourceSet(gold: 20, mana: 0, qi: 0, power: 0));
            f.Processor.Execute(f.State, PlayerId.Player, new PlayUnitCardCommand(
                RelicCollectorRules.CardId,
                new TileCoord(0, 0),
                card1.RuntimeId));

            f.PresentBoard();
            Assert.That(f.BreakVfx.Observe(f.State, f.Board), Is.False, "Stolen weapon must NOT play WeaponBreakVfx on opponent.");
            Assert.That(f.BreakVfx.IsPlaying, Is.False);
            Assert.That(f.StealVfx.Observe(f.State, f.Board), Is.True, "WeaponStealVfx must play on steal.");
            Assert.That(f.StealVfx.IsPlaying, Is.True);
            Assert.That(f.StealVfx.ActiveDonorOwner, Is.EqualTo(PlayerId.AI));
            Assert.That(f.StealVfx.ActiveReceiverOwner, Is.EqualTo(PlayerId.Player));
            Assert.That(f.StealVfx.OverlayCanvas.sortingOrder, Is.EqualTo(WeaponStealVfx.OverlaySortingOrder));
            Assert.That(f.StealVfx.OverlayCanvas.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
            Assert.That(f.StealVfx.OverlayGraphic.raycastTarget, Is.False);

            // Re-observing same state is idempotent.
            Assert.That(f.StealVfx.Observe(f.State, f.Board), Is.False);

            // Sample mid-flight and completion.
            f.StealVfx.Sample(WeaponStealVfx.DurationSeconds * 0.45f);
            Assert.That(f.StealVfx.IsPlaying, Is.True);
            f.StealVfx.Sample(WeaponStealVfx.DurationSeconds + 0.02f);
            Assert.That(f.StealVfx.IsPlaying, Is.False);

            // Case 2: Player ALREADY has HolySword, Opponent equips Lightsaber -> Steal plays Steal VFX AI->Player
            // AND WeaponBreakVfx plays ONLY on Player (replacing old HolySword), NOT on AI!
            f.State.AI.Master.EquipWeapon(LightsaberRules.CardId, 25, 2, AttackType.Melee, DamageType.Physical, sciencePowerUpkeep: 1);
            f.PresentBoard();
            f.BreakVfx.Observe(f.State, f.Board);
            f.StealVfx.Observe(f.State, f.Board);

            var card2 = f.State.Player.Hand.Add(RelicCollectorRules.CardId);
            f.Processor.Execute(f.State, PlayerId.Player, new PlayUnitCardCommand(
                RelicCollectorRules.CardId,
                new TileCoord(1, 0),
                card2.RuntimeId));

            f.PresentBoard();
            Assert.That(f.BreakVfx.Observe(f.State, f.Board), Is.True);
            Assert.That(f.BreakVfx.IsPlayingFor(PlayerId.Player), Is.True, "Own replaced weapon MUST play WeaponBreakVfx.");
            Assert.That(f.BreakVfx.IsPlayingFor(PlayerId.AI), Is.False, "Opponent stolen weapon must NOT play WeaponBreakVfx.");
            Assert.That(f.StealVfx.Observe(f.State, f.Board), Is.True);
            Assert.That(f.StealVfx.IsPlaying, Is.True);

            // Case 3: Online projected state (empty WeaponEvents) + SuppressNextState on reconnect.
            f.BreakVfx.Cancel();
            f.StealVfx.Cancel();
            f.State.ClearWeaponEvents();
            f.State.Player.Master.BreakEquippedWeapon();
            f.State.AI.Master.EquipWeapon(DemonicSwordRules.CardId, 44, 1, AttackType.Melee, DamageType.Physical, grantsLifeSteal: true);
            f.PresentBoard();
            f.BreakVfx.Observe(f.State, f.Board);
            f.StealVfx.Observe(f.State, f.Board);

            // Simulate reconnect suppression: steal must NOT flash.
            f.StealVfx.SuppressNextState();
            f.BreakVfx.SuppressNextState();
            var stolenOnline = f.State.AI.Master.BreakEquippedWeapon();
            f.State.Player.Master.EquipWeapon(stolenOnline);
            f.PresentBoard();
            Assert.That(f.StealVfx.Observe(f.State, f.Board), Is.False);
            Assert.That(f.BreakVfx.Observe(f.State, f.Board), Is.False);
        }

        private static BattleState CreateBattleState(int playerGold)
        {
            var setup = new BattleSetupService();
            var deck = Enumerable.Repeat("Goblin", 33).ToList();
            var state = setup.CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            state.Player.Resources.Add(new ResourceSet(gold: playerGold, mana: 0, qi: 0, power: 0));
            return state;
        }

        private static BattleCommandProcessor CreateProcessor(ICardDefinitionProvider provider)
        {
            return new BattleCommandProcessor(
                new PlayCardService(provider),
                new SpellService(provider),
                new MoveService(),
                new AttackService(new TargetingService()),
                new EndTurnService());
        }

        private sealed class VfxFixture : IDisposable
        {
            internal readonly GameObject Root = new GameObject("RelicCollectorVfxFixture");
            internal readonly BoardPresenter Board;
            internal readonly WeaponBreakVfx BreakVfx;
            internal readonly WeaponStealVfx StealVfx;
            internal readonly BattleBootstrapper Bootstrapper;
            internal readonly LocalBattleGateway Gateway;
            internal readonly BattleCommandProcessor Processor;
            private readonly RectTransform _canvasRect;

            internal BattleState State => Gateway.CurrentBattleState;

            internal VfxFixture()
            {
                var canvas = new GameObject("BattleCanvas", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
                canvas.transform.SetParent(Root.transform, false);
                canvas.renderMode = RenderMode.WorldSpace;
                _canvasRect = (RectTransform)canvas.transform;
                _canvasRect.localScale = Vector3.one * 0.01f;
                _canvasRect.sizeDelta = new Vector2(1920f, 1080f);

                var host = new GameObject("Coordinator");
                host.SetActive(false);
                host.transform.SetParent(Root.transform, false);
                Bootstrapper = host.AddComponent<BattleBootstrapper>();
                BreakVfx = host.AddComponent<WeaponBreakVfx>();
                StealVfx = host.AddComponent<WeaponStealVfx>();
                Set(Bootstrapper, "_startOnAwake", false);
                Set(Bootstrapper, "_autoRunAiTurns", false);
                Set(Bootstrapper, "_returnToDraftSceneWhenRunSessionActive", false);
                Set(Bootstrapper, "_cardCatalogAsset", BoardAnimationControllerTestUtility.CatalogWithBoardVisualsLoaded());

                var boardHost = new GameObject("Board");
                boardHost.SetActive(false);
                boardHost.transform.SetParent(Root.transform, false);
                Board = boardHost.AddComponent<BoardPresenter>();
                Set(Board, "_useResponsiveLayout", false);
                boardHost.SetActive(true);
                Set(Board, "_playerTileViews", MakeTiles(PlayerId.Player));
                Set(Board, "_aiTileViews", MakeTiles(PlayerId.AI));

                var provider = JsonCardDefinitionDatabase
                    .FromJson(File.ReadAllText(CardsJsonPath))
                    .CreateProvider();
                Processor = CreateProcessor(provider);
                var flow = new BattleFlowController(
                    new BattleSetupService(),
                    new MulliganService(),
                    new TurnStartService(),
                    Processor);
                Gateway = new LocalBattleGateway(flow);
                var deck = Enumerable.Repeat("Goblin", 33).ToArray();
                Gateway.StartBattle(new BattleSetupRequest(deck, deck, PlayerId.Player));
                State.SetPhase(PhaseType.Main);
                Set(Bootstrapper, "_battleGateway", Gateway);
                Set(Bootstrapper, "_cardDefinitionProvider", provider);
                host.SetActive(true);
                Canvas.ForceUpdateCanvases();
            }

            internal void PresentBoard()
            {
                Board.Present(State);
                foreach (var tile in Board.PlayerTileViews.Concat(Board.AITileViews))
                {
                    var view = tile.GetComponent<TileTextView>();
                    if (tile.CurrentOccupant != null)
                    {
                        view.SetTile(tile.Title, tile.Content, true);
                        view.PlayIdleAnimation();
                    }

                    Invoke(view, "LateUpdate");
                }
                Canvas.ForceUpdateCanvases();
            }

            private TileView[] MakeTiles(PlayerId owner)
            {
                var tiles = new TileView[10];
                var xBase = owner == PlayerId.Player ? -700f : 120f;
                for (var i = 0; i < tiles.Length; i++)
                {
                    var tile = new GameObject(owner + "Tile" + i, typeof(RectTransform), typeof(Image), typeof(TileView))
                        .GetComponent<TileView>();
                    tile.gameObject.SetActive(false);
                    tile.transform.SetParent(_canvasRect, false);
                    var rect = (RectTransform)tile.transform;
                    rect.anchorMin = Vector2.one * 0.5f;
                    rect.anchorMax = Vector2.one * 0.5f;
                    rect.sizeDelta = new Vector2(120f, 120f);
                    rect.anchoredPosition = new Vector2(xBase + (i % 5) * 130f, -65f + (i / 5) * 130f);
                    tile.Configure(owner, i % 5, i / 5);

                    var label = new GameObject("TileLabel", typeof(RectTransform), typeof(TextMeshProUGUI))
                        .GetComponent<TextMeshProUGUI>();
                    label.transform.SetParent(tile.transform, false);
                    label.rectTransform.sizeDelta = rect.sizeDelta;

                    var visualNode = new GameObject("OccupantVisual", typeof(RectTransform), typeof(Image), typeof(Animator));
                    visualNode.transform.SetParent(tile.transform, false);
                    var visualRect = visualNode.GetComponent<RectTransform>();
                    visualRect.anchorMin = Vector2.one * 0.5f;
                    visualRect.anchorMax = Vector2.one * 0.5f;
                    visualRect.sizeDelta = new Vector2(180f, 180f);

                    var view = tile.gameObject.AddComponent<TileTextView>();
                    Set(view, "_tileView", tile);
                    ((TileView.TileChangedEvent)Get(tile, "_onTileChanged")).AddListener(view.SetTile);
                    Set(view, "_text", label);
                    Set(view, "_battleBootstrapper", Bootstrapper);
                    Set(view, "_occupantVisualRoot", visualRect);
                    Set(view, "_occupantVisualImage", visualNode.GetComponent<Image>());
                    Set(view, "_occupantVisualAnimator", visualNode.GetComponent<Animator>());
                    tile.gameObject.SetActive(true);
                    tiles[i] = tile;
                }

                return tiles;
            }

            private static object Get(object target, string fieldName)
            {
                var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(field, Is.Not.Null, "Missing field " + fieldName);
                return field.GetValue(target);
            }

            private static void Set(object target, string fieldName, object value)
            {
                var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(field, Is.Not.Null, "Missing field " + fieldName);
                field.SetValue(target, value);
            }

            private static void Invoke(object target, string methodName)
            {
                var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(method, Is.Not.Null, "Missing method " + methodName);
                method.Invoke(target, null);
            }

            public void Dispose()
            {
                Object.DestroyImmediate(Root);
            }
        }
    }
}
