using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Presentation.Battle;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class BlueDragonIceBreathVfxTests
    {
        [Test]
        public void BlueDragonIceBreathVfx_LoadsSixHorizontalFramesFromResources()
        {
            var texture = Resources.Load<Texture2D>(BlueDragonIceBreathVfx.SheetResourcePath);
            Assert.That(texture, Is.Not.Null, "BlueDragonIceBreathVfx.png should load from Resources.");
            Assert.That(texture.width, Is.EqualTo(5376));
            Assert.That(texture.height, Is.EqualTo(224));

            var frames = BlueDragonIceBreathVfx.Frames;
            Assert.That(frames, Is.Not.Null);
            Assert.That(frames.Length, Is.EqualTo(BlueDragonIceBreathVfx.FrameCount));
            foreach (var frame in frames)
            {
                Assert.That(frame, Is.Not.Null);
                Assert.That(frame.rect.width, Is.EqualTo(896f));
                Assert.That(frame.rect.height, Is.EqualTo(224f));
            }
        }

        [Test]
        public void EndTurn_BlueDragonRecordsIceBreathCueOnlyWhenOpposingColumnHasTargets()
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var battle = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            battle.SetPhase(PhaseType.Main);

            // Place BlueDragon at Player (1, 0) -> faces AI column 3 (5 - 1 - 1 = 3).
            var dragon = new UnitState("p-blue", "BlueDragon", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Ranged, 30, 100, true, false, 0, races: new[] { UnitRace.Dragon });
            battle.PlayerBoard.Place(dragon.Position, dragon);

            var endTurn = new EndTurnService();

            // 1) Empty opposing column: no ice breath cue recorded.
            endTurn.EndTurn(battle);
            Assert.That(
                battle.AreaSpellEffectEvents.Any(e => e.EffectId == EndTurnService.BlueDragonIceBreathEffectId),
                Is.False,
                "Ice breath cue should not be recorded when no opposing occupants exist in the facing column.");

            // 2) Reset turn to Player and place opposing front & rear units in AI column 3.
            battle.RestoreRuntimeState(battle.TurnNumber + 1, PlayerId.Player, PhaseType.Main);
            var aiFront = new UnitState("ai-front", "Goblin", PlayerId.AI, new TileCoord(3, 0),
                AttackType.Melee, 10, 30, true, false, 0);
            var aiRear = new UnitState("ai-rear", "Goblin", PlayerId.AI, new TileCoord(3, 1),
                AttackType.Melee, 10, 30, true, false, 0);
            battle.AIBoard.Place(aiFront.Position, aiFront);
            battle.AIBoard.Place(aiRear.Position, aiRear);

            endTurn.EndTurn(battle);

            Assert.That(aiFront.IsFrozen, Is.True);
            Assert.That(aiRear.IsFrozen, Is.True);
            var cue = battle.AreaSpellEffectEvents.FirstOrDefault(
                e => e.EffectId == EndTurnService.BlueDragonIceBreathEffectId);
            Assert.That(cue, Is.Not.Null, "Ice breath cue should be recorded when BlueDragon freezes opposing units.");
            Assert.That(cue.SourceOwnerId, Is.EqualTo(PlayerId.Player));
            Assert.That(cue.TargetOwnerId, Is.EqualTo(PlayerId.AI));
            Assert.That(cue.TargetCoords.Count, Is.EqualTo(2));
            Assert.That(cue.TargetCoords[0], Is.EqualTo(new TileCoord(3, 0)));
            Assert.That(cue.TargetCoords[1], Is.EqualTo(new TileCoord(3, 1)));
        }

        [Test]
        public void OnlineFallback_SynthesizesBlueDragonIceBreathCueWhenOlderServerOmitsAreaEvent()
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToArray();
            var battle = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            battle.SetPhase(PhaseType.Main);

            var dragon = new UnitState("p-blue", "BlueDragon", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Ranged, 30, 100, true, false, 0, races: new[] { UnitRace.Dragon });
            var aiFront = new UnitState("ai-front", "Goblin", PlayerId.AI, new TileCoord(3, 0),
                AttackType.Melee, 10, 30, true, false, 0);
            battle.PlayerBoard.Place(dragon.Position, dragon);
            battle.AIBoard.Place(aiFront.Position, aiFront);

            var method = typeof(BattleBootstrapper).GetMethod(
                "BuildOnlineAnimationGroups",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.That(method, Is.Not.Null);

            // 1) Older server sends only TurnEnded + TurnStarted (no AreaSpellEffectTriggered).
            var olderServerEvents = new List<BattleEventDto>
            {
                new BattleEventDto { EventType = BattleEventType.TurnEnded, SourceOwnerId = PlayerId.Player },
                new BattleEventDto { EventType = BattleEventType.TurnStarted, SourceOwnerId = PlayerId.AI },
            };
            var groups = (List<IReadOnlyList<BattleEventDto>>)method.Invoke(null, new object[] { olderServerEvents, battle });
            var synthesized = groups.SelectMany(g => g)
                .Where(e => e.EventType == BattleEventType.AreaSpellEffectTriggered &&
                            e.EffectId == EndTurnService.BlueDragonIceBreathEffectId)
                .ToList();
            Assert.That(synthesized.Count, Is.EqualTo(1));
            Assert.That(synthesized[0].SourceOwnerId, Is.EqualTo(PlayerId.Player));
            Assert.That(synthesized[0].TargetOwnerId, Is.EqualTo(PlayerId.AI));
            Assert.That(synthesized[0].TargetCoords.Count, Is.EqualTo(2));
            Assert.That(synthesized[0].TargetCoords[0].Column, Is.EqualTo(3));

            // 2) Updated server sends explicit cue -> never duplicated.
            var updatedServerEvents = new List<BattleEventDto>
            {
                new BattleEventDto
                {
                    EventType = BattleEventType.AreaSpellEffectTriggered,
                    EffectId = EndTurnService.BlueDragonIceBreathEffectId,
                    CardId = "BlueDragon",
                    SourceCardId = "BlueDragon",
                    SourceOwnerId = PlayerId.Player,
                    TargetOwnerId = PlayerId.AI,
                    TargetCoord = new TileCoordDto { Column = 3, Row = 0 },
                    TargetCoords = new List<TileCoordDto>
                    {
                        new TileCoordDto { Column = 3, Row = 0 },
                        new TileCoordDto { Column = 3, Row = 1 },
                    },
                },
                new BattleEventDto { EventType = BattleEventType.TurnEnded, SourceOwnerId = PlayerId.Player },
                new BattleEventDto { EventType = BattleEventType.TurnStarted, SourceOwnerId = PlayerId.AI },
            };
            var updatedGroups = (List<IReadOnlyList<BattleEventDto>>)method.Invoke(null, new object[] { updatedServerEvents, battle });
            var explicitCount = updatedGroups.SelectMany(g => g)
                .Count(e => e.EventType == BattleEventType.AreaSpellEffectTriggered &&
                            e.EffectId == EndTurnService.BlueDragonIceBreathEffectId);
            Assert.That(explicitCount, Is.EqualTo(1));
        }
    }
}
