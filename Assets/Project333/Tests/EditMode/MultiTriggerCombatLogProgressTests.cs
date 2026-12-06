using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;

namespace Project333.Tests.EditMode
{
    // User decision 2026-12-03: combat-log lines of fixed-count multi-trigger effects end with
    // "(n/total)". The numbers come from authoritative remaining counters, not from the text.
    public sealed class MultiTriggerCombatLogProgressTests
    {
        private static ICardDefinitionProvider Provider() => JsonCardDefinitionDatabase.FromJson(
            File.ReadAllText("Assets/Project333/Resources/Project333/Data/cards.json")).CreateProvider();

        [Test]
        public void FirewallNumbersImmediateHitAndBothTurnStartHitsOutOfThree()
        {
            var state = State(PlayerId.Player, "Firewall", new ResourceSet(4, 0, 0, 0));
            var target = Add(state, PlayerId.AI, 0, 0);

            new SpellService(Provider()).CastScriptedSpell(state, PlayerId.Player, "Firewall", PlayerId.AI, new TileCoord(2, 0));
            Assert.That(state.PersistentEffects.Single().TotalTriggers, Is.EqualTo(3));
            AssertSingleDamageProgress(state, target, 1, 3);

            Tick(state, 2, PlayerId.AI);
            AssertSingleDamageProgress(state, target, 2, 3);
            Tick(state, 3, PlayerId.Player);
            AssertSingleDamageProgress(state, target, 3, 3);
            Assert.That(state.PersistentEffects.Single().IsExpired, Is.True);
        }

        [Test]
        public void BiochemicalBombNumbersEachOfFourGlobalTurnStarts()
        {
            var state = State(PlayerId.Player, "BiochemicalBomb", new ResourceSet(0, 0, 4, 1));
            var target = Add(state, PlayerId.AI, 0, 0, hp: 300);
            new SpellService(Provider()).CastScriptedSpell(state, PlayerId.Player, "BiochemicalBomb", PlayerId.AI, new TileCoord(0, 0));

            for (var trigger = 1; trigger <= 4; trigger++)
            {
                Tick(state, trigger + 1, trigger % 2 == 1 ? PlayerId.AI : PlayerId.Player);
                AssertSingleDamageProgress(state, target, trigger, 4);
            }

            Assert.That(state.PersistentEffects.Single().IsExpired, Is.True);
        }

        [Test]
        public void WhitePhosphorusNumbersEachOfTenTurnEnds()
        {
            var state = State(PlayerId.Player, WhitePhosphorusGrenadeRules.CardId, new ResourceSet(0, 0, 3, 0));
            var target = Add(state, PlayerId.AI, 0, 0, hp: 1000);
            new SpellService(Provider()).CastScriptedSpell(state, PlayerId.Player, WhitePhosphorusGrenadeRules.CardId,
                PlayerId.AI, new TileCoord(0, 0));
            var endTurn = new EndTurnService();

            for (var trigger = 1; trigger <= WhitePhosphorusGrenadeRules.TriggerCount; trigger++)
            {
                state.ClearValuePopupEvents();
                state.RestoreRuntimeState(state.TurnNumber + 1, trigger % 2 == 1 ? PlayerId.Player : PlayerId.AI, PhaseType.Main);
                endTurn.EndTurn(state);
                AssertSingleDamageProgress(state, target, trigger, WhitePhosphorusGrenadeRules.TriggerCount);
            }
        }

        [Test]
        public void TimedBombCountdownCarriesOneAndTwoOfThreeAndDetonationDamageThree()
        {
            var state = State(PlayerId.Player, TimedBombRules.CardId, new ResourceSet(0, 0, 3, 0));
            var target = Add(state, PlayerId.AI, 0, 0, hp: 300);
            new SpellService(Provider()).CastScriptedSpell(state, PlayerId.Player, TimedBombRules.CardId);
            Assert.That(state.PersistentEffects.Single().TotalTriggers, Is.EqualTo(TimedBombRules.TurnStartsUntilDetonation));

            for (var tick = 1; tick <= 2; tick++)
            {
                state.ClearTimedBombCountdownEvents();
                Tick(state, tick + 1, tick % 2 == 1 ? PlayerId.AI : PlayerId.Player);
                var countdown = state.TimedBombCountdownEvents.Single();
                Assert.That(countdown.TotalTriggers, Is.EqualTo(3));
                Assert.That(TriggerProgress.TryResolve(countdown.TotalTriggers, countdown.RemainingTriggersAfter, out var index), Is.True);
                Assert.That(index, Is.EqualTo(tick));
                Assert.That(state.ValuePopupEvents.Any(e => e.RuntimeId == target.RuntimeId), Is.False);
            }

            state.ClearTimedBombCountdownEvents();
            Tick(state, 4, PlayerId.AI);
            Assert.That(state.TimedBombCountdownEvents.Single().RemainingTriggersAfter, Is.Zero);
            AssertSingleDamageProgress(state, target, 3, 3);
        }

        [TestCase("TenThousandYearSnowGinseng")]
        [TestCase("Microreactor")]
        public void PersistentResourceSpellNumbersEachOfThreeOwnTurnStarts(string cardId)
        {
            var state = State(PlayerId.Player, cardId, new ResourceSet(3, 3, 3, 3));
            new SpellService(Provider()).CastPersistentResourceSpell(state, PlayerId.Player, cardId);
            Assert.That(state.PersistentEffects.Single().TotalTriggers, Is.EqualTo(3));

            for (var trigger = 1; trigger <= 3; trigger++)
            {
                state.ClearResourceChangeEvents();
                Tick(state, trigger * 2 + 1, PlayerId.Player);
                var gain = state.ResourceChangeEvents.Single(e => e.SourceCardId == cardId);
                Assert.That(gain.TriggerIndex, Is.EqualTo(trigger));
                Assert.That(gain.TriggerCount, Is.EqualTo(3));
            }

            Assert.That(state.PersistentEffects.Single().IsExpired, Is.True);
        }

        // User decision 2026-12-04: 폐관수련 uses elapsed turn ends out of 7 ("(elapsed/7)"),
        // matching all other multi-trigger spells: 1/7..7/7 on every turn end, and 2/7, 4/7, 6/7 on own-turn-start Qi+2.
        [TestCase(7, false, 0)]
        [TestCase(6, true, 1)]
        [TestCase(5, true, 2)]
        [TestCase(1, true, 6)]
        [TestCase(0, true, 7)]
        [TestCase(-1, false, 0)]
        [TestCase(8, false, 0)]
        public void ClosedDoorTrainingProgressIsElapsedTurnEndsOutOfSeven(int turnEndsRemaining, bool numbered, int expected)
        {
            Assert.That(ClosedDoorTrainingRules.TryGetTurnEndsProgress(turnEndsRemaining, out var elapsed), Is.EqualTo(numbered));
            Assert.That(elapsed, Is.EqualTo(expected));
        }

        [Test]
        public void ClosedDoorTrainingQiLinesCarryTwoFourSixOfSevenAcrossTheLock()
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            state.Player.Master.StartClosedDoorTraining(ClosedDoorTrainingRules.TurnEnds);
            var endTurn = new EndTurnService();
            var turnStart = new TurnStartService();
            var elapsedSeen = new System.Collections.Generic.List<int>();

            for (var turnEnd = 1; turnEnd <= ClosedDoorTrainingRules.TurnEnds; turnEnd++)
            {
                state.ClearResourceChangeEvents();
                endTurn.EndTurn(state);
                turnStart.ResolveTurnStart(state);
                state.SetPhase(PhaseType.Main);
                foreach (var gain in state.ResourceChangeEvents.Where(e => e.SourceCardId == ClosedDoorTrainingRules.CardId))
                {
                    Assert.That(gain.Gained.Qi, Is.EqualTo(ClosedDoorTrainingRules.TurnStartQiGain));
                    Assert.That(gain.TriggerCount, Is.EqualTo(ClosedDoorTrainingRules.TurnEnds));
                    elapsedSeen.Add(gain.TriggerIndex);
                }
            }

            Assert.That(elapsedSeen, Is.EqualTo(new[] { 2, 4, 6 }));
            Assert.That(state.Player.Master.IsInClosedDoorTraining, Is.False);
        }

        [Test]
        public void FormatterAppendsProgressOnlyFromValidServerFields()
        {
            var damage = new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.Damage,
                SourceOwnerId = PlayerId.Player,
                TargetOwnerId = PlayerId.AI,
                SourceCardId = "BiochemicalBomb",
                TargetCardId = "Goblin",
                Amount = 25,
                DamageType = DamageType.Fixed,
                ValueCause = BattleValueChangeCause.BiochemicalBomb,
                TargetHpHistory = { 100, 75 },
                TriggerIndex = 2,
                TriggerCount = 4
            };
            Assert.That(BattleCombatLogEntryFormatter.Format(damage, Name),
                Is.EqualTo("상대방의 고블린이 생화학폭탄 효과로 25의 고정 피해를 입음 (100→75) (2/4)"));

            damage.TriggerIndex = 0;
            damage.TriggerCount = 0;
            Assert.That(BattleCombatLogEntryFormatter.Format(damage, Name), Does.EndWith("(100→75)"));
            damage.TriggerIndex = 5;
            damage.TriggerCount = 4;
            Assert.That(BattleCombatLogEntryFormatter.Format(damage, Name), Does.EndWith("(100→75)"));

            var countdown = new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.TimedBombCountdown,
                SourceOwnerId = PlayerId.AI,
                SourceCardId = TimedBombRules.CardId,
                TriggerIndex = 1,
                TriggerCount = 3
            };
            Assert.That(BattleCombatLogEntryFormatter.Format(countdown, Name), Is.EqualTo("상대방의 시한폭탄 카운트다운 (1/3)"));

            var gain = new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.ResourceGained,
                SourceOwnerId = PlayerId.Player,
                SourceCardId = "Microreactor",
                ResourceType = BattleCombatLogResourceType.Power,
                Amount = 1,
                TriggerIndex = 3,
                TriggerCount = 3
            };
            Assert.That(BattleCombatLogEntryFormatter.Format(gain, Name), Is.EqualTo("초소형 발전기 효과로 플레이어 전력 +1 (3/3)"));

            var training = new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.ResourceGained,
                SourceOwnerId = PlayerId.AI,
                SourceCardId = ClosedDoorTrainingRules.CardId,
                ResourceType = BattleCombatLogResourceType.Qi,
                Amount = ClosedDoorTrainingRules.TurnStartQiGain,
                TriggerIndex = 5,
                TriggerCount = ClosedDoorTrainingRules.TurnEnds
            };
            Assert.That(BattleCombatLogEntryFormatter.Format(training, Name), Is.EqualTo("폐관수련 효과로 상대방 기 +2 (5/7)"));
        }

        [Test]
        public void TimedBombCountdownEntryHoldsTheSpellCardPreview()
        {
            var entry = new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.TimedBombCountdown,
                SourceOwnerId = PlayerId.AI,
                SourceCardId = TimedBombRules.CardId,
                SourcePreview = BattleCombatLogCardSnapshotDto.CreateSpellCard(TimedBombRules.CardId, PlayerId.AI)
            };
            Assert.That(entry.HasHoldPreview, Is.True);
            Assert.That(entry.TryGetSingleCardPreview(out var preview, out var owner), Is.True);
            Assert.That(preview.CardId, Is.EqualTo(TimedBombRules.CardId));
            Assert.That(owner, Is.EqualTo(PlayerId.AI));
        }

        [Test]
        public void TriggerFieldsRoundTripAndOldRecordsStayUnnumbered()
        {
            var settings = new JsonSerializerSettings { Converters = { new StringEnumConverter() } };
            var json = JsonConvert.SerializeObject(new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.TimedBombCountdown,
                TriggerIndex = 2,
                TriggerCount = 3
            }, settings);
            var restored = JsonConvert.DeserializeObject<BattleCombatLogEntryDto>(json, settings);
            Assert.That(restored.EntryType, Is.EqualTo(BattleCombatLogEntryType.TimedBombCountdown));
            Assert.That(restored.TriggerIndex, Is.EqualTo(2));
            Assert.That(restored.TriggerCount, Is.EqualTo(3));

            var old = JsonConvert.DeserializeObject<BattleCombatLogEntryDto>(
                "{\"EntryType\":\"Damage\",\"Amount\":15}", settings);
            Assert.That(old.HasTriggerProgress, Is.False);
        }

        [Test]
        public void ClosedDoorTrainingRecordsOneThroughSevenOnEveryTurnEnd()
        {
            var provider = Provider();
            var state = State(PlayerId.Player, ClosedDoorTrainingRules.CardId, new ResourceSet(0, 5, 0, 0));
            var recorder = new Project333.Runtime.Application.Tutorial.TutorialCombatLogRecorder(state, provider);
            new SpellService(provider).CastScriptedSpell(state, PlayerId.Player, ClosedDoorTrainingRules.CardId);
            recorder.Capture(state);

            var endTurn = new EndTurnService();
            var turnStart = new TurnStartService();
            var domainIndices = new System.Collections.Generic.List<int>();
            var recordedIndices = new System.Collections.Generic.List<int>();

            for (var turnEnd = 1; turnEnd <= ClosedDoorTrainingRules.TurnEnds; turnEnd++)
            {
                endTurn.EndTurn(state);
                var tick = state.PersistentTriggerEvents.Single(e => e.SourceCardId == ClosedDoorTrainingRules.CardId);
                Assert.That(tick.TriggerCount, Is.EqualTo(ClosedDoorTrainingRules.TurnEnds));
                Assert.That(tick.IsTurnEnd, Is.True);
                domainIndices.Add(tick.TriggerIndex);

                turnStart.ResolveTurnStart(state);
                state.SetPhase(PhaseType.Main);
                var entries = recorder.Capture(state);
                var logEntry = entries.Single(e =>
                    e.EntryType == BattleCombatLogEntryType.PersistentEffectTriggered &&
                    e.SourceCardId == ClosedDoorTrainingRules.CardId);
                Assert.That(logEntry.TriggerCount, Is.EqualTo(ClosedDoorTrainingRules.TurnEnds));
                Assert.That(logEntry.HasHoldPreview, Is.True);
                recordedIndices.Add(logEntry.TriggerIndex);
            }

            Assert.That(domainIndices, Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6, 7 }));
            Assert.That(recordedIndices, Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6, 7 }));
            Assert.That(state.Player.Master.IsInClosedDoorTraining, Is.False);
        }

        [Test]
        public void FirewallEmptyRowEmitsFallbackOneTwoThreeWithoutDuplicatingHits()
        {
            var provider = Provider();
            var state = State(PlayerId.Player, "Firewall", new ResourceSet(4, 0, 0, 0));
            // Row 0 on AI board is empty (Master is at (2, 1)).
            new SpellService(provider).CastScriptedSpell(state, PlayerId.Player, "Firewall", PlayerId.AI, new TileCoord(2, 0));
            var castTick = state.PersistentTriggerEvents.Single(e => e.SourceCardId == "Firewall");
            Assert.That(castTick.TriggerIndex, Is.EqualTo(1));
            Assert.That(castTick.TriggerCount, Is.EqualTo(3));

            // Turn start 1: still empty -> fallback (2/3)
            Tick(state, 2, PlayerId.AI);
            var secondTick = state.PersistentTriggerEvents.Single(e => e.SourceCardId == "Firewall");
            Assert.That(secondTick.TriggerIndex, Is.EqualTo(2));
            Assert.That(secondTick.TriggerCount, Is.EqualTo(3));

            // Turn start 2: add target on row 0 -> damage carries (3/3), no duplicate fallback
            var target = Add(state, PlayerId.AI, 0, 0);
            Tick(state, 3, PlayerId.Player);
            AssertSingleDamageProgress(state, target, 3, 3);
            Assert.That(state.PersistentTriggerEvents.Any(e => e.SourceCardId == "Firewall"), Is.False);
        }

        [Test]
        public void WhitePhosphorusEmptyZoneEmitsFallbackOneThroughTenOnEveryTurnEnd()
        {
            var provider = Provider();
            var state = State(PlayerId.Player, WhitePhosphorusGrenadeRules.CardId, new ResourceSet(0, 0, 3, 0));
            // Columns 0..1 on AI board are empty (Master is at (2, 1)).
            new SpellService(provider).CastScriptedSpell(state, PlayerId.Player, WhitePhosphorusGrenadeRules.CardId,
                PlayerId.AI, new TileCoord(0, 0));
            var endTurn = new EndTurnService();
            var seen = new System.Collections.Generic.List<int>();

            for (var trigger = 1; trigger <= WhitePhosphorusGrenadeRules.TriggerCount; trigger++)
            {
                state.ClearValuePopupEvents();
                state.RestoreRuntimeState(state.TurnNumber + 1, trigger % 2 == 1 ? PlayerId.Player : PlayerId.AI, PhaseType.Main);
                endTurn.EndTurn(state);
                var tick = state.PersistentTriggerEvents.Single(e => e.SourceCardId == WhitePhosphorusGrenadeRules.CardId);
                Assert.That(tick.TriggerCount, Is.EqualTo(WhitePhosphorusGrenadeRules.TriggerCount));
                Assert.That(tick.IsTurnEnd, Is.True);
                seen.Add(tick.TriggerIndex);
            }

            Assert.That(seen, Is.EqualTo(Enumerable.Range(1, WhitePhosphorusGrenadeRules.TriggerCount).ToArray()));
        }

        [Test]
        public void BiochemicalBombEmitsFallbackWhenZoneIsEmpty()
        {
            var provider = Provider();
            var state = State(PlayerId.Player, "BiochemicalBomb", new ResourceSet(0, 0, 4, 1));
            // Move AI Master to (4, 1) so the left 4x2 zone (columns 0..3) is completely empty.
            state.AIBoard.Move(state.AI.Master.Position, new TileCoord(4, 1));
            new SpellService(provider).CastScriptedSpell(state, PlayerId.Player, "BiochemicalBomb", PlayerId.AI, new TileCoord(0, 0));

            for (var trigger = 1; trigger <= 4; trigger++)
            {
                Tick(state, trigger + 1, trigger % 2 == 1 ? PlayerId.AI : PlayerId.Player);
                var tick = state.PersistentTriggerEvents.Single(e => e.SourceCardId == "BiochemicalBomb");
                Assert.That(tick.TriggerIndex, Is.EqualTo(trigger));
                Assert.That(tick.TriggerCount, Is.EqualTo(4));
            }
        }

        [Test]
        public void TutorialRecorderCapturesTimedBombCountdownsAndPersistentEffectTriggers()
        {
            var provider = Provider();
            var state = State(PlayerId.Player, TimedBombRules.CardId, new ResourceSet(0, 0, 3, 0));
            var recorder = new Project333.Runtime.Application.Tutorial.TutorialCombatLogRecorder(state, provider);
            new SpellService(provider).CastScriptedSpell(state, PlayerId.Player, TimedBombRules.CardId);
            recorder.Capture(state);

            var endTurn = new EndTurnService();
            var turnStart = new TurnStartService();
            var countdownIndices = new System.Collections.Generic.List<int>();
            for (var tick = 1; tick <= 2; tick++)
            {
                endTurn.EndTurn(state);
                turnStart.ResolveTurnStart(state);
                state.SetPhase(PhaseType.Main);
                var entries = recorder.Capture(state);
                var cd = entries.Single(e => e.EntryType == BattleCombatLogEntryType.TimedBombCountdown);
                Assert.That(cd.TriggerCount, Is.EqualTo(3));
                Assert.That(cd.HasHoldPreview, Is.True);
                countdownIndices.Add(cd.TriggerIndex);
            }

            Assert.That(countdownIndices, Is.EqualTo(new[] { 1, 2 }));
        }

        [Test]
        public void PersistentEffectTriggeredFormatsAndHoldsSingleCardPreview()
        {
            var entry = new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.PersistentEffectTriggered,
                SourceOwnerId = PlayerId.Player,
                SourceCardId = ClosedDoorTrainingRules.CardId,
                SourcePreview = BattleCombatLogCardSnapshotDto.CreateSpellCard(ClosedDoorTrainingRules.CardId, PlayerId.Player),
                TriggerIndex = 3,
                TriggerCount = 7
            };

            Assert.That(BattleCombatLogEntryFormatter.Format(entry, Name), Is.EqualTo("플레이어의 폐관수련 발동 (3/7)"));
            Assert.That(entry.HasHoldPreview, Is.True);
            Assert.That(entry.TryGetSingleCardPreview(out var preview, out var owner), Is.True);
            Assert.That(preview.CardId, Is.EqualTo(ClosedDoorTrainingRules.CardId));
            Assert.That(owner, Is.EqualTo(PlayerId.Player));
        }

        private static void AssertSingleDamageProgress(BattleState state, OccupantState target, int index, int total)
        {
            var hit = state.ValuePopupEvents.Single(e => e.RuntimeId == target.RuntimeId && !e.IsHealing);
            Assert.That(hit.Amount, Is.GreaterThan(0));
            Assert.That(hit.TriggerIndex, Is.EqualTo(index), "trigger index");
            Assert.That(hit.TriggerCount, Is.EqualTo(total), "trigger count");
        }

        private static BattleState State(PlayerId caster, string cardId, ResourceSet resources)
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, caster, PhaseType.Main);
            state.ClearCardDrawEvents();
            state.GetPlayer(caster).Hand.Add(cardId);
            state.GetPlayer(caster).Resources.Add(resources);
            return state;
        }

        private static UnitState Add(BattleState state, PlayerId owner, int column, int row, int hp = 100)
        {
            var target = new UnitState(Guid.NewGuid().ToString("N"), "test-target", owner, new TileCoord(column, row),
                AttackType.Melee, 1, hp, true, false, 0);
            state.GetBoard(owner).Place(target.Position, target);
            return target;
        }

        private static void Tick(BattleState state, int turn, PlayerId active)
        {
            state.ClearValuePopupEvents();
            state.RestoreRuntimeState(turn, active, PhaseType.TurnStart);
            new TurnStartService().ResolveTurnStart(state);
        }

        private static string Name(string cardId) => cardId switch
        {
            "Goblin" => "고블린",
            "BiochemicalBomb" => "생화학폭탄",
            "TimedBomb" => "시한폭탄",
            "Microreactor" => "초소형 발전기",
            "ClosedDoorTraining" => "폐관수련",
            _ => cardId
        };
    }
}
