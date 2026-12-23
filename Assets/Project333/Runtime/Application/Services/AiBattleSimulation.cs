#nullable enable
using System;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Services
{
    internal sealed class AiBattleSimulation
    {
        private readonly ICardDefinitionProvider _provider;
        private readonly ICardUpgradeLevelProvider _levels;
        private readonly ReseedableRandom _random;
        private readonly BattleCommandProcessor _processor;
        private readonly TurnStartService _turnStartService;
        private readonly EndTurnService _endTurnService;

        public AiBattleSimulation(ICardDefinitionProvider provider, ICardUpgradeLevelProvider levels)
        {
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));
            _levels = levels ?? ZeroCardUpgradeLevelProvider.Instance;
            _random = new ReseedableRandom(7919);
            var targeting = new TargetingService();
            var summon = new SummonService();
            var playCard = new PlayCardService(_provider, summon, _levels);
            var spell = new SpellService(_provider, _levels, _random.Next);
            var move = new MoveService();
            var attack = new AttackService(targeting, _random.Next);
            _endTurnService = new EndTurnService(_random);
            _processor = new BattleCommandProcessor(playCard, spell, move, attack, _endTurnService);
            _turnStartService = new TurnStartService(new ScienceUpkeepService(), new RobotFactoryService(_provider, _random), _random.Next);
        }

        public BattleState? Apply(BattleState source, AiAction action, int sample)
        {
            return ApplyForPlayer(source, PlayerId.AI, action, sample);
        }

        public BattleState? ApplyForPlayer(BattleState source, PlayerId actorId, AiAction action, int sample)
        {
            var copy = AiBattleStateCopy.Create(source);
            // Independent scenario RNG. Never consume or clone the authoritative battle's random stream.
            _random.Reseed(ScenarioSeed(source, sample));
            try
            {
                foreach (var command in action.Commands)
                {
                    var mapped = actorId == PlayerId.AI
                        ? RemapScenarioHandCard(copy, command, action.HandIndex)
                        : command;
                    _processor.Execute(copy, actorId, mapped);
                    if (copy.IsEnded) break;
                }
                if (!copy.IsEnded && copy.Phase == PhaseType.TurnStart)
                {
                    _turnStartService.ResolveTurnStart(copy);
                }
                return copy;
            }
            catch (Exception error) when (error is InvalidOperationException || error is ArgumentException)
            {
                // The shared rules, not the candidate generator, are the final legality authority.
                return null;
            }
        }

        // Only actions or transitions that genuinely involve RNG need dual-sample evaluation.
        // Purely deterministic plays/attacks run once, cutting CPU cost roughly in half.
        public bool RequiresRandomSampling(BattleState state, AiAction action)
        {
            if (state == null || action == null || action.Commands.Length == 0) return false;
            var cmd = action.Commands[0];
            if (cmd is AttackCommand attack)
            {
                var attacker = state.AIBoard.GetOccupant(attack.AttackerCoord);
                if (attacker != null && (attacker.IsUnderHuanShu || attacker.CardId == "Hero"))
                {
                    return true;
                }
            }
            else if (cmd is CastScriptedSpellCommand spell)
            {
                if (string.Equals(spell.CardId, "RandomBox", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(spell.CardId, "HuanShu", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            else if (cmd is EndTurnCommand)
            {
                // Check whether opponent or AI turn start has random generators (RandomMachine / RobotFactory).
                foreach (var occupant in state.PlayerBoard.EnumerateOccupants())
                {
                    if (occupant != null && occupant.IsAlive && !occupant.EffectsSuppressed &&
                        (occupant.CardId == RandomMachineRules.CardId || occupant.CardId == "RobotFactory"))
                    {
                        return true;
                    }
                }
            }

            // If AI has armed IllusionArray or enemy has hidden traps and this is an attack,
            // keep conservative sampling for attacks on enemy board when traps exist.
            if (cmd is AttackCommand && state.GetArmedTrapCount(PlayerId.Player) > 0)
            {
                return false; // Hidden enemy traps are not simulated by identity anyway.
            }

            foreach (var occupant in state.AIBoard.EnumerateOccupants())
            {
                if (occupant != null && occupant.IsAlive && occupant.IsUnderHuanShu && cmd is AttackCommand)
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasOpponentTurnEndDamageRisk(BattleState state)
        {
            if (state.IsEnded || state.ActivePlayerId != PlayerId.Player || state.Phase != PhaseType.Main) return false;
            // Check after upkeep and turn-start hazards: a previously drained dragon can reactivate,
            // while a dragon removed by that transition can no longer trigger its end-turn effect.
            foreach (var occupant in state.PlayerBoard.EnumerateOccupants())
            {
                if (!occupant.IsAlive || occupant.EffectsSuppressed) continue;
                if (occupant.CardId == "RedDragon" || occupant.CardId == "BlueDragon") return true;
            }

            // White Phosphorus Grenade burns 2x2 tiles on EVERY turn end (including opponent's).
            foreach (var effect in state.PersistentEffects)
            {
                if (effect == null || effect.IsExpired || effect.RemainingTriggers <= 0) continue;
                if (!string.Equals(effect.EffectId, WhitePhosphorusGrenadeRules.EffectId, StringComparison.Ordinal)) continue;
                var targetOwner = effect.TargetsOwnerBoard ? effect.OwnerId : state.GetOpponent(effect.OwnerId).Id;
                if (targetOwner == PlayerId.AI) return true;
            }

            return false;
        }

        public BattleState ProjectOpponentTurnEnd(BattleState source, int sample)
        {
            var copy = AiBattleStateCopy.Create(source);
            // Resolve public automatic effects with the real rules, including defenses and destruction chains.
            // The opponent's unknown main-phase actions are absent; this is a survival forecast only.
            _random.Reseed(ScenarioSeed(source, sample));
            _endTurnService.EndTurn(copy);
            // Stop before our next draw/resource step, so hypothetical extra income cannot fund a play.
            return copy;
        }

        private static int ScenarioSeed(BattleState source, int sample) =>
            7919 + sample * 104729 + source.TurnNumber * 31;

        private static IBattleCommand RemapScenarioHandCard(BattleState state, IBattleCommand command, int handIndex)
        {
            if (handIndex < 0 || command is not IHandCardCommand hand || string.IsNullOrEmpty(hand.HandCardRuntimeId) ||
                state.AI.Hand.Contains(hand.CardId, hand.HandCardRuntimeId)) return command;
            // A newly replicated card has a different GUID in each isolated random scenario.
            if (handIndex >= state.AI.Hand.Count || state.AI.Hand.Cards[handIndex].CardId != hand.CardId)
                throw new InvalidOperationException("The planned hand card is unavailable in this scenario.");
            var id = state.AI.Hand.Cards[handIndex].RuntimeId;
            return command switch
            {
                PlayUnitCardCommand c => new PlayUnitCardCommand(c.CardId, c.TargetCoord, id, c.HasDeployTarget, c.DeployTargetOwnerId, c.DeployTargetCoord),
                PlayBuildingCardCommand c => new PlayBuildingCardCommand(c.CardId, c.TargetCoord, id, c.HasDeployTarget, c.DeployTargetOwnerId, c.DeployTargetCoord),
                CastDamageSpellCommand c => new CastDamageSpellCommand(c.CardId, c.TargetOwnerId, c.TargetCoord, id),
                CastWeaponSpellCommand c => new CastWeaponSpellCommand(c.CardId, c.TargetOwnerId, c.TargetCoord, id, c.HasDeployTarget, c.DeployTargetOwnerId, c.DeployTargetCoord),
                InstallTrapCommand c => new InstallTrapCommand(c.CardId, id),
                CastPersistentResourceSpellCommand c => new CastPersistentResourceSpellCommand(c.CardId, id),
                CastScriptedSpellCommand c when c.HasTarget => new CastScriptedSpellCommand(c.CardId, c.TargetOwnerId, c.TargetCoord, id),
                CastScriptedSpellCommand c => new CastScriptedSpellCommand(c.CardId, id),
                _ => command
            };
        }

        private sealed class ReseedableRandom : Random
        {
            private Random _inner;

            public ReseedableRandom(int seed)
            {
                _inner = new Random(seed);
            }

            public void Reseed(int seed)
            {
                _inner = new Random(seed);
            }

            public override int Next() => _inner.Next();
            public override int Next(int maxValue) => _inner.Next(maxValue);
            public override int Next(int minValue, int maxValue) => _inner.Next(minValue, maxValue);
            public override double NextDouble() => _inner.NextDouble();
            public override void NextBytes(byte[] buffer) => _inner.NextBytes(buffer);
        }
    }
}
