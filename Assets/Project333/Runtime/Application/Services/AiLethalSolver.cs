#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Services
{
    /// <summary>
    /// Fast bounded DFS dedicated to finding multi-step lethal lines (up to 8 actions deep)
    /// that exceed normal beam search depth. Immediately bails out in O(board + hand) with
    /// zero simulations whenever upper-bound lethal damage cannot reach the enemy master.
    /// </summary>
    internal sealed class AiLethalSolver
    {
        private const int MaxLethalDepth = 8;
        private static readonly int[] IterativeDepthCaps = { 1, 2, 3, 5, MaxLethalDepth };
        private readonly AiActionGenerator _generator;
        private readonly AiBattleSimulation _simulation;
        private readonly ICardDefinitionProvider _provider;
        private readonly TargetingService _targeting = new TargetingService();

        /// <summary>
        /// CC-20261209-05: remember the deepest remaining depth each state was searched with, so a shorter path
        /// reaching a state first met deep in the tree is searched again; and when the opponent has hidden traps,
        /// lead a pure-attack lethal line with its weakest attacker so a trap cancels the least important hit.
        /// </summary>
        public bool DepthAwareVisited { get; set; }

        public AiLethalSolver(
            ICardDefinitionProvider provider,
            AiActionGenerator generator,
            AiBattleSimulation simulation)
        {
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));
            _generator = generator ?? throw new ArgumentNullException(nameof(generator));
            _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
        }

        public List<IBattleCommand>? TryFindGuaranteedLethal(
            BattleState rootState,
            Stopwatch watch,
            int maxSimulationsAllowed,
            double maxMillisecondsAllowed,
            ref int simulationCounter)
        {
            if (rootState == null || rootState.IsEnded || rootState.ActivePlayerId != PlayerId.AI ||
                rootState.Phase != PhaseType.Main || maxSimulationsAllowed < 8)
            {
                return null;
            }

            if (!HasLethalUpperBound(rootState))
            {
                return null;
            }

            var simLimit = simulationCounter + maxSimulationsAllowed;
            var timeLimit = watch.Elapsed.TotalMilliseconds + maxMillisecondsAllowed;
            var path = new List<IBattleCommand>(MaxLethalDepth);

            // Iterative deepening guarantees shortest lethal first (e.g. 1-action Meteor kill
            // before 2-action Master-attack + Meteor), avoiding redundant moves and saving CPU.
            for (var step = 0; step < IterativeDepthCaps.Length; step++)
            {
                if (simulationCounter >= simLimit || watch.Elapsed.TotalMilliseconds >= timeLimit)
                {
                    break;
                }

                var depthCap = IterativeDepthCaps[step];
                path.Clear();
                var visited = new Dictionary<string, int>();
                if (Search(rootState, 0, depthCap, path, visited, watch, simLimit, timeLimit, ref simulationCounter))
                {
                    // Verify deterministic lethal on a second RNG seed so random effects (e.g. HuanShu)
                    // are never mistaken for guaranteed lethal.
                    if (simulationCounter + path.Count <= simLimit && VerifyGuaranteed(rootState, path, ref simulationCounter))
                    {
                        return DepthAwareVisited
                            ? LeadWithWeakestAttackerAgainstHiddenTraps(rootState, path, simLimit, ref simulationCounter)
                            : path;
                    }
                }
            }

            return null;
        }

        private bool HasLethalUpperBound(BattleState state)
        {
            var enemyMasterHp = state.Player.Master.CurrentHp;
            if (enemyMasterHp <= 0) return true;

            var upperBound = 0;
            var aiSpellPower = SpellPowerRules.GetTotal(state, PlayerId.AI);
            var readyNonMasterAttackers = 0;

            foreach (var unit in state.AIBoard.EnumerateOccupants())
            {
                if (unit == null || !unit.IsAlive || unit.CannotAttack || unit.HasSummoningSickness ||
                    unit.RemainingAttacksThisTurn <= 0 || unit.Attack <= 0)
                {
                    continue;
                }

                if (!(unit is MasterState)) readyNonMasterAttackers++;
                var perHit = unit.Attack + (unit.DamageType == DamageType.Magic ? aiSpellPower : 0);
                if (unit.IsHiding) perHit *= 2;
                upperBound += perHit * Math.Max(1, unit.EffectiveHitsPerAttack) * Math.Max(1, unit.RemainingAttacksThisTurn);
            }

            // Active destruction-chain buildings on either board (e.g., NuclearPowerPlant deals 50 to all).
            foreach (var occupant in state.PlayerBoard.EnumerateOccupants())
                if (OccupantDestructionService.HasActiveDestructionEffect(occupant)) upperBound += 60;
            foreach (var occupant in state.AIBoard.EnumerateOccupants())
                if (OccupantDestructionService.HasActiveDestructionEffect(occupant)) upperBound += 60;

            // Affordable direct damage / AoE / rush / attack buff cards in AI hand.
            var extraGoldFromPowerPlant = 0;
            foreach (var occupant in state.AIBoard.EnumerateOccupants())
                if (occupant != null && occupant.IsAlive && occupant.CardId == PowerPlantRules.CardId &&
                    ActiveEffectService.CanActivate(state, PlayerId.AI, occupant.Position))
                    extraGoldFromPowerPlant += 2;

            var totalRes = state.AI.Resources.Mana + state.AI.Resources.Qi + state.AI.Resources.Power + state.AI.Resources.Gold + extraGoldFromPowerPlant;
            // First pass: include affordable immediate resource-burst spells (PowerBank, ManaStoneBundle, ManaStone).
            for (var i = 0; i < state.AI.Hand.Count; i++)
            {
                try
                {
                    if (_provider.GetRequired(state.AI.Hand.Cards[i].CardId) is ScriptedSpellCardDefinition burst &&
                        state.AI.Resources.CanAfford(burst.Cost))
                    {
                        if (burst.EffectId == PowerBankRules.EffectId || burst.EffectId == ManaStoneBundleRules.EffectId)
                            totalRes += 6;
                        else if (burst.EffectId == ManaStoneRules.EffectId)
                            totalRes += 3;
                    }
                }
                catch { }
            }

            for (var i = 0; i < state.AI.Hand.Count; i++)
            {
                var cardId = state.AI.Hand.Cards[i].CardId;
                try
                {
                    var def = _provider.GetRequired(cardId);
                    var cost = def.Cost.Mana + def.Cost.Qi + def.Cost.Power + def.Cost.Gold;
                    if (cost > totalRes) continue;
                    if (def is DamageSpellCardDefinition dmg)
                    {
                        upperBound += dmg.Damage + 9 + (dmg.DamageType == DamageType.Magic ? aiSpellPower : 0);
                    }
                    else if (def is WeaponSpellCardDefinition weapon)
                    {
                        var master = state.AI.Master;
                        if (master != null && master.IsAlive && !master.CannotAttack && master.RemainingAttacksThisTurn > 0)
                        {
                            upperBound += weapon.Attack +
                                (WeaponRules.IsUpgradeableWeaponCard(weapon.CardId)
                                    ? SpellUpgradeRules.GetLevelBonus(SpellUpgradeRules.MaxLevel)
                                    : 0) +
                                (weapon.DamageType == DamageType.Magic ? aiSpellPower : 0);
                        }
                    }
                    else if (def is ScriptedSpellCardDefinition script)
                    {
                        if (script.Damage > 0)
                            upperBound += script.Damage + 9 + (script.DamageType == DamageType.Magic ? aiSpellPower : 0);
                        else if (script.EffectId == DaehwandanCardRules.EffectId)
                            upperBound += script.EffectAmount + 25;
                        else if (script.EffectId == BioEnhancerRules.EffectId && readyNonMasterAttackers > 0)
                            upperBound += script.EffectAmount * 2;
                        else if (script.EffectId == ManaPotionRules.EffectId ||
                                 script.EffectId == MagicAmplificationCircleRules.EffectId)
                            upperBound += 40;
                        else if (script.EffectId == GuRules.EffectId && GuRules.TryFindDestination(state, PlayerId.AI, out _))
                        {
                            // Stolen enemy Rush unit can contribute immediate lethal damage on top of clearing a blocker.
                            var bestRush = 0;
                            foreach (var enemy in state.PlayerBoard.EnumerateOccupants())
                            {
                                if (enemy != null && enemy.IsAlive && enemy.Kind == OccupantKind.Unit &&
                                    enemy.HasRush && !enemy.EffectsSuppressed && !enemy.IsHiding && !enemy.IsSealbound)
                                {
                                    var rushDmg = enemy.Attack * Math.Max(1, enemy.EffectiveHitsPerAttack);
                                    if (rushDmg > bestRush) bestRush = rushDmg;
                                }
                            }
                            upperBound += bestRush;
                        }
                    }
                    else if (def is UnitCardDefinition unitDef)
                    {
                        if (unitDef.HasRush || unitDef.CanAttackOnSummon)
                            upperBound += (unitDef.Attack + 3) * Math.Max(1, unitDef.HitsPerAttack);
                        if (unitDef.CardId == "RedDragon")
                            upperBound += 20 + aiSpellPower;
                    }
                }
                catch
                {
                    // Ignore unknown card ids safely.
                }
            }

            // Include end-turn RedDragon / WhitePhosphorus / Fallout tick damage.
            foreach (var occupant in state.AIBoard.EnumerateOccupants())
                if (occupant != null && occupant.IsAlive && !occupant.EffectsSuppressed && occupant.CardId == "RedDragon")
                    upperBound += 20 + aiSpellPower;
            var enemyMasterCol = state.Player.Master.Position.Column;
            foreach (var effect in state.PersistentEffects)
            {
                if (effect == null || effect.IsExpired || effect.RemainingTriggers <= 0) continue;
                if (!string.Equals(effect.EffectId, WhitePhosphorusGrenadeRules.EffectId, StringComparison.Ordinal)) continue;
                var targetOwner = effect.TargetsOwnerBoard ? effect.OwnerId : state.GetOpponent(effect.OwnerId).Id;
                if (targetOwner == PlayerId.Player &&
                    WhitePhosphorusGrenadeRules.ContainsColumn(effect.TargetStartColumn, enemyMasterCol))
                {
                    upperBound += Math.Max(WhitePhosphorusGrenadeRules.BaseDamage, effect.EffectDamage);
                }
            }
            upperBound += state.PlayerBoard.FalloutStacks * NuclearRules.FalloutDamage;

            return upperBound >= enemyMasterHp;
        }

        private bool Search(
            BattleState state,
            int depth,
            int depthCap,
            List<IBattleCommand> path,
            Dictionary<string, int> visited,
            Stopwatch watch,
            int simLimit,
            double timeLimit,
            ref int simulationCounter)
        {
            if (depth >= depthCap || simulationCounter >= simLimit || watch.Elapsed.TotalMilliseconds >= timeLimit)
            {
                return false;
            }

            var key = AiBattleStateCopy.PositionKey(state);
            var remaining = depthCap - depth;
            if (visited.TryGetValue(key, out var searchedRemaining))
            {
                // Legacy behaviour skips every revisit; the depth-aware rule only skips revisits that have no
                // more remaining depth than the earlier visit, so a shorter path can still finish the line.
                if (!DepthAwareVisited || searchedRemaining >= remaining) return false;
            }
            visited[key] = remaining;

            var candidates = CollectLethalCandidates(state);
            for (var i = 0; i < candidates.Count; i++)
            {
                if (simulationCounter >= simLimit || watch.Elapsed.TotalMilliseconds >= timeLimit) return false;
                var action = candidates[i];
                if (depth + action.Commands.Length > depthCap) continue;

                simulationCounter++;
                var next = _simulation.Apply(state, action, 0);
                if (next == null) continue;

                if (next.IsEnded)
                {
                    if (next.Result.HasWinner && next.Result.Winner == PlayerId.AI)
                    {
                        for (var c = 0; c < action.Commands.Length; c++) path.Add(action.Commands[c]);
                        return true;
                    }
                    continue;
                }

                if (depth + action.Commands.Length >= depthCap) continue;
                if (next.ActivePlayerId != PlayerId.AI || next.Phase != PhaseType.Main) continue;

                // Only recurse if this step actually reduced enemy master HP, chipped/cleared a blocker,
                // buffed attack, generated resources, or summoned a rush attacker.
                var masterDamaged = next.Player.Master.CurrentHp < state.Player.Master.CurrentHp;
                var blockerProgress = TotalMasterBlockerHp(next) < TotalMasterBlockerHp(state);
                var gainedPlay = action.Commands[0] is PlayUnitCardCommand ||
                                 action.Commands[0] is ActivateEffectCommand ||
                                 action.Commands[0] is CastScriptedSpellCommand;
                if (!masterDamaged && !blockerProgress && !gainedPlay) continue;

                var prevCount = path.Count;
                for (var c = 0; c < action.Commands.Length; c++) path.Add(action.Commands[c]);
                if (Search(next, depth + action.Commands.Length, depthCap, path, visited, watch, simLimit, timeLimit, ref simulationCounter))
                {
                    return true;
                }
                path.RemoveRange(prevCount, path.Count - prevCount);
            }

            // Also check if EndTurn alone finishes off the enemy master (RedDragon / Fallout / WhitePhosphorus / TimedBomb).
            if (depth > 0 && depth < depthCap && simulationCounter < simLimit && watch.Elapsed.TotalMilliseconds < timeLimit)
            {
                simulationCounter++;
                var afterEnd = _simulation.Apply(state, new AiAction(-1, new EndTurnCommand()), 0);
                if (afterEnd != null && afterEnd.IsEnded && afterEnd.Result.HasWinner && afterEnd.Result.Winner == PlayerId.AI)
                {
                    path.Add(new EndTurnCommand());
                    return true;
                }
            }

            return false;
        }

        // A pure-attack lethal line (optionally closed by EndTurn) is reordered to lead with the weakest non-master
        // attacker when the opponent holds hidden traps. The reordered line is used only if it still wins on both
        // RNG seeds; any other line, or a failed check, keeps the solver's original order.
        private List<IBattleCommand> LeadWithWeakestAttackerAgainstHiddenTraps(
            BattleState rootState, List<IBattleCommand> path, int simLimit, ref int simulationCounter)
        {
            if (rootState.Player.HiddenTrapCount <= 0 || path.Count < 2) return path;
            var attackCount = path.Count;
            if (path[attackCount - 1] is EndTurnCommand) attackCount--;
            if (attackCount < 2) return path;
            var strength = new int[attackCount];
            for (var i = 0; i < attackCount; i++)
            {
                if (path[i] is not AttackCommand attack) return path;
                var attacker = rootState.AIBoard.GetOccupant(attack.AttackerCoord);
                if (attacker == null) return path;
                strength[i] = attacker is MasterState
                    ? int.MaxValue
                    : Math.Max(0, attacker.Attack) * Math.Max(1, attacker.EffectiveHitsPerAttack);
            }

            var weakest = 0;
            for (var i = 1; i < attackCount; i++)
            {
                if (strength[i] < strength[weakest]) weakest = i;
            }
            if (weakest == 0 || strength[weakest] >= strength[0]) return path;

            var reordered = new List<IBattleCommand>(path.Count) { path[weakest] };
            for (var i = 0; i < path.Count; i++)
            {
                if (i != weakest) reordered.Add(path[i]);
            }
            if (simulationCounter + reordered.Count * 2 > simLimit) return path;
            return VerifyGuaranteed(rootState, reordered, ref simulationCounter, 0) &&
                   VerifyGuaranteed(rootState, reordered, ref simulationCounter, 1)
                ? reordered
                : path;
        }

        private bool VerifyGuaranteed(BattleState rootState, List<IBattleCommand> path, ref int simulationCounter, int sample = 1)
        {
            var current = rootState;
            for (var i = 0; i < path.Count; i++)
            {
                simulationCounter++;
                var next = _simulation.Apply(current, new AiAction(0, path[i]), sample);
                if (next == null) return false;
                current = next;
                if (current.IsEnded)
                {
                    return current.Result.HasWinner && current.Result.Winner == PlayerId.AI;
                }
            }
            return current.IsEnded && current.Result.HasWinner && current.Result.Winner == PlayerId.AI;
        }

        private List<AiAction> CollectLethalCandidates(BattleState state)
        {
            var all = _generator.Generate(state);
            var filtered = new List<AiAction>();
            var masterPos = state.Player.Master.Position;
            var frontMasterCoord = new TileCoord(masterPos.Column, 0);

            for (var i = 0; i < all.Count; i++)
            {
                var action = all[i];
                if (action.Commands.Length == 0) continue;
                var cmd = action.Commands[0];
                if (cmd is AttackCommand atk)
                {
                    var attacker = state.AIBoard.GetOccupant(atk.AttackerCoord);
                    if (attacker != null && attacker.IsUnderHuanShu) continue; // Never rely on random confusion for lethal DFS.
                    var target = state.PlayerBoard.GetOccupant(atk.TargetCoord);
                    if (target == null) continue;
                    if (target is MasterState ||
                        atk.TargetCoord == frontMasterCoord ||
                        target.HasActiveShielder ||
                        OccupantDestructionService.HasActiveDestructionEffect(target))
                    {
                        filtered.Add(action);
                    }
                }
                else if (cmd is CastDamageSpellCommand dmg)
                {
                    var target = state.GetBoard(dmg.TargetOwnerId).GetOccupant(dmg.TargetCoord);
                    if (target == null) continue;
                    if ((dmg.TargetOwnerId == PlayerId.Player && (target is MasterState || dmg.TargetCoord == frontMasterCoord || target.HasActiveShielder)) ||
                        OccupantDestructionService.HasActiveDestructionEffect(target))
                    {
                        filtered.Add(action);
                    }
                }
                else if (cmd is CastWeaponSpellCommand)
                {
                    var master = state.AI.Master;
                    if (master != null && master.IsAlive && !master.CannotAttack && master.RemainingAttacksThisTurn > 0)
                    {
                        filtered.Add(action);
                    }
                }
                else if (cmd is CastScriptedSpellCommand script)
                {
                    if (IsLethalScriptSpell(state, script))
                    {
                        filtered.Add(action);
                    }
                }
                else if (cmd is PlayUnitCardCommand playUnit)
                {
                    try
                    {
                        if (_provider.GetRequired(playUnit.CardId) is UnitCardDefinition u)
                        {
                            var isDeployDamageLethalCandidate = false;
                            if (DeployRules.GetDamageAmount(playUnit.CardId) > 0 && playUnit.HasDeployTarget)
                            {
                                var deployTarget = state.GetBoard(playUnit.DeployTargetOwnerId).GetOccupant(playUnit.DeployTargetCoord);
                                if (deployTarget != null &&
                                    ((playUnit.DeployTargetOwnerId == PlayerId.Player &&
                                      (deployTarget is MasterState || playUnit.DeployTargetCoord == frontMasterCoord || deployTarget.HasActiveShielder)) ||
                                     OccupantDestructionService.HasActiveDestructionEffect(deployTarget)))
                                {
                                    isDeployDamageLethalCandidate = true;
                                }
                            }

                            if (u.HasRush || u.CanAttackOnSummon || u.CardId == "RedDragon" || isDeployDamageLethalCandidate)
                            {
                                // Keep only one empty-tile placement per (card, deployTarget) to prevent branching explosion.
                                var alreadyAdded = false;
                                for (var k = 0; k < filtered.Count; k++)
                                {
                                    if (filtered[k].Commands[0] is PlayUnitCardCommand existing &&
                                        existing.CardId == playUnit.CardId &&
                                        existing.HasDeployTarget == playUnit.HasDeployTarget &&
                                        (!playUnit.HasDeployTarget ||
                                         (existing.DeployTargetOwnerId == playUnit.DeployTargetOwnerId &&
                                          existing.DeployTargetCoord == playUnit.DeployTargetCoord)))
                                    {
                                        alreadyAdded = true;
                                        break;
                                    }
                                }
                                if (!alreadyAdded) filtered.Add(action);
                            }
                        }
                    }
                    catch { }
                }
                else if (cmd is ActivateEffectCommand act)
                {
                    var occ = state.AIBoard.GetOccupant(act.SourceCoord);
                    if (occ != null && occ.CardId == PowerPlantRules.CardId)
                    {
                        filtered.Add(action);
                    }
                }
            }

            return filtered;
        }

        private bool IsLethalScriptSpell(BattleState state, CastScriptedSpellCommand script)
        {
            try
            {
                if (!(_provider.GetRequired(script.CardId) is ScriptedSpellCardDefinition def)) return false;
                if (def.Damage > 0)
                {
                    if (def.EffectId == FireSpearRules.EffectId)
                        return script.TargetOwnerId == PlayerId.Player && script.TargetCoord.Column == state.Player.Master.Position.Column;
                    if (def.EffectId == "firewall")
                        return script.TargetOwnerId == PlayerId.Player && script.TargetCoord.Row == state.Player.Master.Position.Row;
                    if (def.EffectId == WhitePhosphorusGrenadeRules.EffectId)
                        return script.TargetOwnerId == PlayerId.Player &&
                               WhitePhosphorusGrenadeRules.ContainsColumn(script.TargetCoord.Column, state.Player.Master.Position.Column);
                    return true; // Meteor, Earthquake, Nuclear, etc.
                }

                if (def.EffectId == FormlessPoisionRules.EffectId)
                {
                    if (script.TargetOwnerId != PlayerId.Player) return false;
                    var target = state.PlayerBoard.GetOccupant(script.TargetCoord);
                    if (target == null || !target.IsAlive) return false;
                    var frontMasterCoord = new TileCoord(state.Player.Master.Position.Column, 0);
                    return script.TargetCoord.Equals(frontMasterCoord) ||
                           target.HasActiveShielder ||
                           OccupantDestructionService.HasActiveDestructionEffect(target);
                }

                if (def.EffectId == GuRules.EffectId)
                {
                    if (script.TargetOwnerId != PlayerId.Player || !GuRules.TryFindDestination(state, PlayerId.AI, out _))
                        return false;
                    var target = state.PlayerBoard.GetOccupant(script.TargetCoord);
                    if (target == null || !target.IsAlive) return false;
                    var frontMasterCoord = new TileCoord(state.Player.Master.Position.Column, 0);
                    return script.TargetCoord.Equals(frontMasterCoord) ||
                           target.HasActiveShielder ||
                           (target.HasRush && !target.EffectsSuppressed && target.Attack > 0);
                }

                if (def.EffectId == CryoGrenadeRules.EffectId)
                {
                    // Freezing an enemy front-row blocker or Shielder disables front-row blocking (DoesNotBlockFrontRow)
                    // so melee attackers can bypass directly into enemy Master for lethal!
                    if (script.TargetOwnerId != PlayerId.Player) return false;
                    var startCol = script.TargetCoord.Column;
                    var frontCoord = new TileCoord(state.Player.Master.Position.Column, 0);
                    var front = state.PlayerBoard.GetOccupant(frontCoord);
                    if (front != null && front.IsAlive && !front.DoesNotBlockFrontRow && !front.IsSealbound &&
                        CryoGrenadeRules.ContainsColumn(startCol, frontCoord.Column))
                        return true;
                    foreach (var occ in state.PlayerBoard.EnumerateOccupants())
                    {
                        if (occ != null && occ.IsAlive && occ.HasActiveShielder && !occ.IsFrozen &&
                            CryoGrenadeRules.ContainsColumn(startCol, occ.Position.Column))
                            return true;
                    }
                    return false;
                }

                if (def.EffectId == EmpRules.EffectId)
                {
                    // Draining an enemy Science front-row blocker or Shielder disables front-row blocking for melee lethal!
                    var frontCoord = new TileCoord(state.Player.Master.Position.Column, 0);
                    var front = state.PlayerBoard.GetOccupant(frontCoord);
                    if (front != null && front.IsAlive && !front.DoesNotBlockFrontRow &&
                        EmpRules.IsAffectedTarget(front) && !front.IsDrained)
                        return true;
                    foreach (var occ in state.PlayerBoard.EnumerateOccupants())
                    {
                        if (occ != null && occ.IsAlive && occ.HasActiveShielder &&
                            EmpRules.IsAffectedTarget(occ) && !occ.IsDrained)
                            return true;
                    }
                    return false;
                }

                if (def.EffectId == FlashbangRules.EffectId)
                {
                    // Unstealth or suppress lethal counterattack from enemy blockers/master during multi-hit lethal.
                    foreach (var occ in state.PlayerBoard.EnumerateOccupants())
                    {
                        if (occ != null && occ.IsAlive && !occ.IsSealbound &&
                            (occ.IsHiding || (!occ.CannotCounterattack && occ.Attack >= 10)))
                            return true;
                    }
                    return false;
                }

                if (def.EffectId == JetpackRules.EffectId)
                {
                    if (script.TargetOwnerId != PlayerId.AI) return false;
                    var ally = state.AIBoard.GetOccupant(script.TargetCoord);
                    if (ally == null || !ally.IsAlive || ally.HasFlying || ally.AttackType != AttackType.Melee ||
                        ally.CannotAttack || ally.HasSummoningSickness || ally.RemainingAttacksThisTurn <= 0 ||
                        ally.Attack <= 0)
                    {
                        return false;
                    }
                    var frontMasterCoord = new TileCoord(state.Player.Master.Position.Column, 0);
                    var front = state.PlayerBoard.GetOccupant(frontMasterCoord);
                    return front != null && front.IsAlive && !front.DoesNotBlockFrontRow;
                }

                return def.EffectId == DaehwandanCardRules.EffectId ||
                       def.EffectId == BioEnhancerRules.EffectId ||
                       def.EffectId == ManaPotionRules.EffectId ||
                       def.EffectId == MagicAmplificationCircleRules.EffectId ||
                       def.EffectId == ManaStoneRules.EffectId ||
                       def.EffectId == ManaStoneBundleRules.EffectId ||
                       def.EffectId == PowerBankRules.EffectId;
            }
            catch
            {
                return false;
            }
        }

        private static int TotalMasterBlockerHp(BattleState state)
        {
            var totalHp = 0;
            var frontCoord = new TileCoord(state.Player.Master.Position.Column, 0);
            var front = state.PlayerBoard.GetOccupant(frontCoord);
            if (front != null && front.IsAlive && !front.DoesNotBlockFrontRow)
            {
                totalHp += Math.Max(1, front.CurrentHp);
            }
            foreach (var occ in state.PlayerBoard.EnumerateOccupants())
            {
                if (occ != null && occ.IsAlive && occ.HasActiveShielder && !occ.Position.Equals(frontCoord))
                {
                    totalHp += Math.Max(1, occ.CurrentHp);
                }
            }
            return totalHp;
        }
    }
}
