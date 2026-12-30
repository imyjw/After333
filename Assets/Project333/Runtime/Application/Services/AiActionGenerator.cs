using System;
using System.Collections.Generic;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Services
{
    internal sealed class AiAction
    {
        public readonly IBattleCommand[] Commands;
        public readonly int Priority;
        public int HandIndex = -1;
        public AiAction(int priority, params IBattleCommand[] commands) { Priority = priority; Commands = commands; }
    }

    internal sealed class AiActionGenerator
    {
        internal static readonly TileCoord[] Coordinates = {
            new TileCoord(2,1), new TileCoord(2,0), new TileCoord(1,1), new TileCoord(1,0),
            new TileCoord(3,1), new TileCoord(3,0), new TileCoord(0,1), new TileCoord(0,0),
            new TileCoord(4,1), new TileCoord(4,0)
        };
        private readonly Dictionary<string, CardDefinition> _cards = new Dictionary<string, CardDefinition>(StringComparer.Ordinal);
        private readonly TargetingService _targeting;
        private readonly AiProducerProtectionPolicy _protectionPolicy;
        private readonly bool _useSmartPruning;

        /// <summary>
        /// CC-20261209-08: also emit two-command actions [disable spell, melee attack on a defender it disables] so the
        /// search scores the pair as one step instead of pruning the disable spell before the attack is ever tried.
        /// </summary>
        public bool GenerateCounterDisableCombos { get; set; }

        public AiActionGenerator(ICardDefinitionProvider provider, TargetingService targeting)
            : this(provider, targeting, new AiProducerProtectionPolicy(provider), true) { }
        internal AiActionGenerator(ICardDefinitionProvider provider, TargetingService targeting,
            AiProducerProtectionPolicy protectionPolicy, bool useSmartPruning = true)
        {
            _protectionPolicy = protectionPolicy;
            _targeting = targeting;
            _useSmartPruning = useSmartPruning;
            foreach (var card in provider.GetAll()) _cards[card.CardId] = card;
        }

        // Public-board-only actions (attacks and board actives) for 2-Ply opponent reply evaluation.
        // Strictly never inspects opponent hand, deck, or armed traps.
        public List<AiAction> GeneratePublicBoardActions(BattleState state, PlayerId actorId)
        {
            var actions = new List<AiAction>();
            if (state.IsEnded || state.ActivePlayerId != actorId || state.Phase != PhaseType.Main) return actions;
            var actorBoard = state.GetBoard(actorId);
            var enemyBoard = state.GetOpponentBoard(actorId);
            foreach (var source in Coordinates)
            {
                if (ActiveEffectService.CanActivate(state, actorId, source))
                {
                    var activeOccupant = actorBoard.GetOccupant(source);
                    if (R320Rules.IsR320(activeOccupant))
                    {
                        var repairTarget = R320Rules.FindSameColumnRobotTarget(state, actorId, source);
                        if (repairTarget != null && repairTarget.CurrentHp < repairTarget.MaxHp)
                            actions.Add(new AiAction(80, new ActivateEffectCommand(source, activeOccupant.RuntimeId)));
                    }
                    else if (activeOccupant != null && activeOccupant.CardId == PowerPlantRules.CardId)
                    {
                        actions.Add(new AiAction(65, new ActivateEffectCommand(source, activeOccupant.RuntimeId)));
                    }
                }

                var unit = actorBoard.GetOccupant(source);
                if (unit == null || !unit.IsAlive || unit.CannotAttack || unit.HasSummoningSickness ||
                    unit.RemainingAttacksThisTurn <= 0 || unit.Attack <= 0 ||
                    !ManaCannonRules.CanPayAttackCost(state, unit)) continue;

                foreach (var target in Coordinates)
                {
                    if (!_targeting.CanTarget(state, actorId, source, target)) continue;
                    var defender = enemyBoard.GetOccupant(target);
                    if (defender == null || !defender.IsAlive) continue;
                    var priority = defender is MasterState ? 110
                        : OccupantDestructionService.HasActiveDestructionEffect(defender) ? 105
                        : (AiPositionEvaluator.IsResourceProducer(defender) ||
                           AiPositionEvaluator.IsActivePowerSatelliteWithUpkeepAlly(enemyBoard, defender)) ? 104
                        : 100;
                    actions.Add(new AiAction(priority, new AttackCommand(source, target)));
                }
            }

            // Include opponent's single best public BlueDragon aim reposition when currently facing an empty column,
            // so 2-Ply reply anticipates opponent sliding BlueDragon to freeze a high-value AI unit.
            foreach (var source in Coordinates)
            {
                var occ = actorBoard.GetOccupant(source);
                if (occ == null || !occ.IsAlive || !occ.CanMove || occ.CannotMoveDueToState ||
                    occ.EffectsSuppressed || occ.CardId != "BlueDragon") continue;
                var curFacingCol = BoardState.ColumnCount - 1 - source.Column;
                var curFacingValue = ScoreColumnTargets(enemyBoard, curFacingCol);
                TileCoord bestTargetCoord = default;
                var bestGain = 0;
                for (var col = 0; col < BoardState.ColumnCount; col++)
                {
                    if (col == source.Column) continue;
                    var dest = new TileCoord(col, source.Row);
                    if (actorBoard.GetOccupant(dest) != null) continue;
                    var gain = ScoreColumnTargets(enemyBoard, BoardState.ColumnCount - 1 - col) - curFacingValue;
                    if (gain > bestGain)
                    {
                        bestGain = gain;
                        bestTargetCoord = dest;
                    }
                }
                if (bestGain >= 20)
                {
                    actions.Add(new AiAction(96, new MoveOccupantCommand(source, bestTargetCoord)));
                    break;
                }
            }

            return actions;
        }

        private static int ScoreColumnTargets(BoardState targetBoard, int col)
        {
            var score = 0;
            for (var row = 0; row < BoardState.RowCount; row++)
            {
                var occ = targetBoard.GetOccupant(new TileCoord(col, row));
                if (occ == null || !occ.IsAlive || occ.IsFrozen || occ.IsSealbound) continue;
                if (occ is MasterState) score += Math.Max(0, occ.Attack - 3);
                else score += Math.Max(10, occ.Attack) + (AiPositionEvaluator.IsResourceProducer(occ) ? 18 : 0);
            }
            return score;
        }

        public List<AiAction> Generate(BattleState state)
        {
            var actions = new List<AiAction>();
            if (state.IsEnded || state.ActivePlayerId != PlayerId.AI || state.Phase != PhaseType.Main) return actions;
            var needsSciencePower = _useSmartPruning && HasSciencePowerDemand(state, _cards);
            var hasUnaffordableHandCard = _useSmartPruning && HasUnaffordableCardInHand(state, _cards);
            foreach (var source in Coordinates)
            {
                if (ActiveEffectService.CanActivate(state, PlayerId.AI, source))
                {
                    var activeOccupant = state.AIBoard.GetOccupant(source);
                    if (GigaFactoryRules.IsGigaFactory(activeOccupant))
                    {
                        if (state.AI.Hand.Count < state.AI.MaxHandSize)
                        {
                            foreach (var copyCoord in Coordinates)
                            {
                                var copyTarget = state.AIBoard.GetOccupant(copyCoord);
                                if (GigaFactoryRules.IsEligibleCopyTarget(copyTarget))
                                {
                                    var copyPrio = 78;
                                    if (_useSmartPruning && _cards.TryGetValue(copyTarget.CardId, out var copyDef) && copyDef.Cost != null)
                                    {
                                        var copyCost = copyDef.Cost.Mana + copyDef.Cost.Qi + copyDef.Cost.Power + copyDef.Cost.Gold;
                                        copyPrio += Math.Min(10, copyCost);
                                        if (copyCost >= 6 || state.AI.Resources.CanAfford(copyDef.Cost)) copyPrio += 4;
                                    }
                                    actions.Add(new AiAction(copyPrio, new ActivateEffectCommand(source, activeOccupant.RuntimeId, copyCoord)));
                                }
                            }
                        }
                    }
                    else
                    {
                        var shouldOfferAiActive = true;
                        var activePrio = 80;
                        if (R320Rules.IsR320(activeOccupant))
                        {
                            var repairTarget = R320Rules.FindSameColumnRobotTarget(state, PlayerId.AI, source);
                            shouldOfferAiActive = repairTarget != null && repairTarget.CurrentHp < repairTarget.MaxHp;
                            activePrio = 86;
                        }
                        else if (activeOccupant != null && activeOccupant.CardId == PowerPlantRules.CardId && needsSciencePower)
                        {
                            // Convert 1G -> 2P before attacks/plays consume Gold so Science combos & upkeep stay funded.
                            activePrio = 103;
                        }
                        if (shouldOfferAiActive)
                            actions.Add(new AiAction(activePrio, new ActivateEffectCommand(source, activeOccupant.RuntimeId)));
                    }
                }
                var unit = state.AIBoard.GetOccupant(source);
                if (unit == null || !unit.IsAlive || unit.CannotAttack || unit.HasSummoningSickness ||
                    unit.RemainingAttacksThisTurn <= 0 || unit.Attack <= 0 ||
                    !ManaCannonRules.CanPayAttackCost(state, unit)) continue;
                foreach (var target in Coordinates)
                    if (_targeting.CanTarget(state, PlayerId.AI, source, target))
                    {
                        var priority = _useSmartPruning
                            ? ComputeAttackPriority(state, unit, target)
                            : 100;
                        actions.Add(new AiAction(priority, new AttackCommand(source, target)));
                    }
            }
            // Round-robin placements/targets prevents one hand card from consuming the entire search budget.
            var handGroups = new List<List<AiAction>>();
            var seenCards = new HashSet<string>();
            // User policy (2026-10-26): never summon into a tile hazard while a safe empty tile exists.
            var avoidHazardTiles = AiMovementPolicy.HasSafeEmptyTile(state);
            for (var handIndex = 0; handIndex < state.AI.Hand.Count; handIndex++)
            {
                var hand = state.AI.Hand.Cards[handIndex];
                if (!_cards.TryGetValue(hand.CardId, out var definition) ||
                    !state.AI.Resources.CanAfford(definition.Cost) ||
                    !seenCards.Add(hand.CardId + ":" + hand.IsTemporaryReplicate)) continue;
                var group = new List<AiAction>();
                if (definition is UnitCardDefinition || definition is BuildingCardDefinition)
                {
                    var boostSpellAmpRear = _useSmartPruning &&
                        definition.CardId == MagicAmplificationCircleRules.CardId &&
                        HasMagicDamageOpportunity(state, definition.Cost);
                    var candidateCoords = SelectStrategicPlacementTiles(state, definition, avoidHazardTiles);
                    // Keep flat priority 70 for ordinary placements so round-robin interleaving across
                    // hand cards stays intact; only prioritize MagicAmplificationCircle ahead of magic spells this turn.
                    var tempBonus = _useSmartPruning && hand.IsTemporaryReplicate ? 4 : 0;
                    if (DeployRules.RequiresTargetSelection(definition.CardId))
                    {
                        AddDeployTargetedSummons(group, state, definition, hand.RuntimeId, candidateCoords, tempBonus, boostSpellAmpRear);
                    }
                    else
                    {
                        for (var ci = 0; ci < candidateCoords.Count; ci++)
                        {
                            var coord = candidateCoords[ci];
                            group.Add(CreateSummonAction(definition, hand.RuntimeId, coord, tempBonus, boostSpellAmpRear, 70, false, default, default));
                        }
                    }
                }
                if (definition is DamageSpellCardDefinition)
                {
                    var tempBonus = _useSmartPruning && hand.IsTemporaryReplicate ? 4 : 0;
                    foreach (var owner in new[] { PlayerId.Player, PlayerId.AI })
                        foreach (var coord in Coordinates)
                            if (state.GetBoard(owner).GetOccupant(coord) is OccupantState o && o.CanBeAffected)
                            {
                                // Never waste search budget testing self-damage spells on own non-destruction units.
                                if (_useSmartPruning && owner == PlayerId.AI &&
                                    !OccupantDestructionService.HasActiveDestructionEffect(o))
                                    continue;
                                group.Add(new AiAction(90 + tempBonus, new CastDamageSpellCommand(hand.CardId, owner, coord, hand.RuntimeId)));
                            }
                }
                else if (definition is TrapSpellCardDefinition)
                {
                    var duplicate = false;
                    foreach (var trap in state.ArmedTraps)
                        if (trap != null && trap.OwnerId == PlayerId.AI && trap.CardId == hand.CardId)
                        { duplicate = true; break; }
                    if (!duplicate && state.AI.Master.IsAlive)
                        group.Add(new AiAction(80, new InstallTrapCommand(hand.CardId, hand.RuntimeId)));
                }
                else if (definition is WeaponSpellCardDefinition weapon)
                {
                    var master = state.AI.Master;
                    if (master != null && WeaponRules.IsLegalTarget(state, PlayerId.AI, PlayerId.AI, master.Position))
                    {
                        var requiresDeploy = DeployRules.RequiresTargetSelection(weapon.CardId);
                        var redundantSameWeapon = _useSmartPruning &&
                            !hand.IsTemporaryReplicate &&
                            !requiresDeploy &&
                            master.HasEquippedWeapon &&
                            string.Equals(master.EquippedWeaponCardId, weapon.CardId, StringComparison.Ordinal) &&
                            master.EquippedWeaponDurability >= weapon.Durability;
                        if (!redundantSameWeapon)
                        {
                            var tempBonus = _useSmartPruning && hand.IsTemporaryReplicate ? 4 : 0;
                            if (requiresDeploy && DeployRules.HasAnyLegalTarget(state, PlayerId.AI, weapon.CardId))
                            {
                                AddDeployTargetedWeaponCasts(group, state, weapon, master.Position, hand.RuntimeId, tempBonus);
                            }
                            else
                            {
                                group.Add(new AiAction(86 + tempBonus,
                                    new CastWeaponSpellCommand(hand.CardId, PlayerId.AI, master.Position, hand.RuntimeId)));
                            }
                        }
                    }
                }
                else if (definition is PersistentResourceSpellCardDefinition)
                    group.Add(new AiAction(80 + (_useSmartPruning && hand.IsTemporaryReplicate ? 4 : 0), new CastPersistentResourceSpellCommand(hand.CardId, hand.RuntimeId)));
                else if (definition is ScriptedSpellCardDefinition script)
                    AddScript(group, state, script, hand.RuntimeId, _useSmartPruning, _cards, hasUnaffordableHandCard, hand.IsTemporaryReplicate);
                foreach (var action in group) action.HandIndex = handIndex;
                handGroups.Add(group);
            }
            for (var index = 0; index < 100; index++)
            {
                var added = false;
                foreach (var group in handGroups)
                    if (index < group.Count) { actions.Add(group[index]); added = true; }
                if (!added) break;
            }
            foreach (var source in Coordinates)
            {
                var unit = state.AIBoard.GetOccupant(source);
                if (unit == null || !unit.IsAlive || !unit.CanMove || unit.CannotMoveDueToState) continue;
                foreach (var target in Coordinates)
                {
                    if (source == target) continue;
                    var occupant = state.AIBoard.GetOccupant(target);
                    if (occupant != null && (!occupant.CanMove || !occupant.IsAlive || occupant.CannotMoveDueToState)) continue;
                    var move = new MoveOccupantCommand(source, target);
                    var escapesHazard = AiMovementPolicy.IsHazardEscapeCandidate(state, move);
                    var emergencyMasterSave = AiMovementPolicy.IsEmergencyMasterProtectionMove(state, move);
                    if (AiMovementPolicy.ScoreUsingCardCosts(state, move, _protectionPolicy) <= 0 && !escapesHazard && !emergencyMasterSave) continue;
                    // Inspect threatened occupants and emergency Master-protection moves before ordinary plays exhaust the search budget.
                    var movePriority = escapesHazard ? 96
                        : (emergencyMasterSave || state.AI.Master.CurrentHp < 40) ? 95
                        : AiMovementPolicy.GainsTacticalPositioning(state, move) ? 65
                        : 20;
                    actions.Add(new AiAction(movePriority, move));
                }
            }
            if (GenerateCounterDisableCombos) AddCounterDisableCombos(state, actions);
            actions.Add(new AiAction(-1, new EndTurnCommand()));
            // Stable ordering is part of reproducibility; never sort on generated runtime GUIDs.
            var indexed = new List<KeyValuePair<int, AiAction>>();
            for (var i = 0; i < actions.Count; i++) indexed.Add(new KeyValuePair<int, AiAction>(i, actions[i]));
            indexed.Sort((a, b) => a.Value.Priority == b.Value.Priority ? a.Key.CompareTo(b.Key) : b.Value.Priority.CompareTo(a.Value.Priority));
            actions.Clear();
            foreach (var item in indexed) actions.Add(item.Value);
            PrioritizeTacticalTargets(state, actions);
            _protectionPolicy.OrderProtectionMoves(state, actions);
            return actions;
        }

        // A melee attack is answered by a simultaneous counter from a melee defender that can still counter. When a
        // stun/freeze/drain spell in hand would switch that counter off, pair the spell with the attack: a hidden
        // Assassin / Master Assassin then kills, survives and re-hides; any melee attacker avoids the return damage.
        private void AddCounterDisableCombos(BattleState state, List<AiAction> actions)
        {
            var disables = new List<AiAction>();
            var attacks = new List<AiAction>();
            foreach (var action in actions)
            {
                if (action.Commands.Length != 1) continue;
                if (action.Commands[0] is AttackCommand) attacks.Add(action);
                else if (action.Commands[0] is CastScriptedSpellCommand spell && IsCounterDisableSpell(spell.CardId)) disables.Add(action);
            }
            if (disables.Count == 0 || attacks.Count == 0) return;
            var combos = new List<AiAction>();
            foreach (var attackAction in attacks)
            {
                var attack = (AttackCommand)attackAction.Commands[0];
                var attacker = state.AIBoard.GetOccupant(attack.AttackerCoord);
                var defender = state.PlayerBoard.GetOccupant(attack.TargetCoord);
                if (attacker == null || defender == null || !attacker.IsAlive || !defender.IsAlive ||
                    attacker.AttackType != AttackType.Melee || attacker.IsUnderHuanShu || HeroRules.IsHero(attacker) ||
                    defender.AttackType != AttackType.Melee || defender.Attack <= 0 || defender.CannotCounterattack) continue;
                var counter = EstimateCounterDamage(state, defender, attacker);
                var rehides = attacker.IsHiding && !attacker.EffectsSuppressed &&
                    (AssassinRules.IsAssassin(attacker) || MasterAssassinRules.IsMasterAssassin(attacker));
                if (counter <= 0 || (counter < attacker.CurrentHp && counter < 15 && !rehides)) continue;
                foreach (var disableAction in disables)
                {
                    var spell = (CastScriptedSpellCommand)disableAction.Commands[0];
                    if (!DisablesCounterOf(state, spell, defender)) continue;
                    combos.Add(new AiAction(Math.Max(disableAction.Priority, attackAction.Priority) + 4, spell, attack)
                    {
                        HandIndex = disableAction.HandIndex
                    });
                }
            }
            actions.AddRange(combos);
        }

        private bool IsCounterDisableSpell(string cardId)
        {
            if (!_cards.TryGetValue(cardId, out var definition) || !(definition is ScriptedSpellCardDefinition scripted)) return false;
            return scripted.EffectId == AcupointSealRules.EffectId || scripted.EffectId == CryoGrenadeRules.EffectId ||
                   scripted.EffectId == FlashbangRules.EffectId || scripted.EffectId == EmpRules.EffectId;
        }

        private bool DisablesCounterOf(BattleState state, CastScriptedSpellCommand spell, OccupantState defender)
        {
            if (!_cards.TryGetValue(spell.CardId, out var definition) || !(definition is ScriptedSpellCardDefinition scripted)) return false;
            if (defender.IsSealbound || defender.IsInvincible && scripted.EffectId == EmpRules.EffectId) return false;
            switch (scripted.EffectId)
            {
                case AcupointSealRules.EffectId:
                    return spell.HasTarget && spell.TargetOwnerId == PlayerId.Player && spell.TargetCoord.Equals(defender.Position);
                case CryoGrenadeRules.EffectId:
                    return spell.HasTarget && spell.TargetOwnerId == PlayerId.Player &&
                           CryoGrenadeRules.ContainsColumn(spell.TargetCoord.Column, defender.Position.Column);
                case FlashbangRules.EffectId:
                    return true;
                case EmpRules.EffectId:
                    return defender is UnitState unit && (unit.IsScience || unit.SciencePowerUpkeep > 0);
                default:
                    return false;
            }
        }

        private static int EstimateCounterDamage(BattleState state, OccupantState defender, OccupantState attacker)
        {
            var raw = SpellPowerRules.ApplyCurrent(state, defender.OwnerId, defender.Attack, defender.DamageType);
            var perHit = DamageResolutionRules.ResolveIncomingDamage(attacker, raw, defender.DamageType,
                DamageResolutionRules.ShouldHalveForFlying(defender, attacker), false,
                DamageResolutionRules.GetTargetDamageMultiplier(defender, attacker));
            return perHit * Math.Max(1, defender.EffectiveHitsPerAttack);
        }

        private static void PrioritizeTacticalTargets(BattleState state, List<AiAction> actions)
        {
            // Inspect master damage and destruction chains before ordinary actions consume the
            // search budget. Interleave attacks and spells so neither can crowd the other out.
            // This is search order only; the shared simulation still decides whether an action helps.
            var groups = new[]
            {
                new List<AiAction>(), new List<AiAction>(),
                new List<AiAction>(), new List<AiAction>()
            };
            var ordinary = new List<AiAction>();
            foreach (var action in actions)
            {
                var group = TacticalTargetGroup(state, action.Commands[0]);
                if (group >= 0) groups[group].Add(action);
                else ordinary.Add(action);
            }
            actions.Clear();
            for (var index = 0; ; index++)
            {
                var added = false;
                foreach (var group in groups)
                    if (index < group.Count) { actions.Add(group[index]); added = true; }
                if (!added) break;
            }
            actions.AddRange(ordinary);
        }

        private static int ComputeAttackPriority(BattleState state, OccupantState attacker, TileCoord targetCoord)
        {
            var defender = state.PlayerBoard.GetOccupant(targetCoord);
            if (defender == null || !defender.IsAlive) return 95;
            var rawPacket = SpellPowerRules.ApplyCurrent(state, PlayerId.AI, attacker.Attack, attacker.DamageType);
            var perHit = DamageResolutionRules.ResolveIncomingDamage(
                defender,
                rawPacket,
                attacker.DamageType,
                DamageResolutionRules.ShouldHalveForFlying(attacker, defender),
                attacker.IsHiding,
                DamageResolutionRules.GetTargetDamageMultiplier(attacker, defender));
            var estDmg = perHit * Math.Max(1, attacker.EffectiveHitsPerAttack);
            if (estDmg <= 0 && !defender.IsInvincible) return 60;

            var enemyHasPublicTrap = Math.Max(state.GetArmedTrapCount(PlayerId.Player), state.Player.HiddenTrapCount) > 0;
            var isHighValueCarry = HeroRules.IsHero(attacker) ||
                attacker.CardId == "SkyBattleship" ||
                attacker.CardId == "RedDragon" ||
                attacker.CardId == "BlueDragon" ||
                attacker.CardId == "GreenDragon" ||
                attacker.Attack * Math.Max(1, attacker.EffectiveHitsPerAttack) >= 45;
            var trapProbeShift = enemyHasPublicTrap && isHighValueCarry ? -3 : 0;

            if (defender is MasterState)
            {
                return estDmg >= defender.CurrentHp ? 112 : 101 + trapProbeShift;
            }
            var isUnrevivedPhoenix = defender.CardId == PhoenixRules.CardId && !defender.ReviveUsed && !defender.EffectsSuppressed;
            var kills = estDmg >= defender.CurrentHp && !defender.CanTriggerEndure && !defender.IsInvincible && !isUnrevivedPhoenix;
            var takesCounter = defender.Attack > 0 && !defender.CannotCounterattack && defender.AttackType == attacker.AttackType;
            var counterPerHit = takesCounter
                ? DamageResolutionRules.ResolveIncomingDamage(
                    attacker,
                    SpellPowerRules.ApplyCurrent(state, PlayerId.Player, defender.Attack, defender.DamageType),
                    defender.DamageType,
                    DamageResolutionRules.ShouldHalveForFlying(defender, attacker),
                    false,
                    DamageResolutionRules.GetTargetDamageMultiplier(defender, attacker))
                : 0;
            var attackerDies = takesCounter &&
                counterPerHit * Math.Max(1, defender.EffectiveHitsPerAttack) >= attacker.CurrentHp &&
                !attacker.CanTriggerEndure;
            var bonus = trapProbeShift;
            if (attacker.CardId == ManaCannonRules.CardId && !attacker.EffectsSuppressed)
                bonus += 4;
            if (attacker.CardId == StealthBomberRules.CardId && defender.Kind == OccupantKind.Building && !attacker.IsHiding)
                bonus += 5;
            if (kills)
            {
                if (HeroRules.IsHero(attacker)) bonus += 5;
                else if (MasterAssassinRules.IsMasterAssassin(attacker)) bonus += 4;
                else if (AssassinRules.IsAssassin(attacker)) bonus += 3;
                // Permanently finishing an already-revived Phoenix in the same turn is high value.
                if (defender.CardId == PhoenixRules.CardId && defender.ReviveUsed) bonus += 6;
                // Finish 1-HP post-Endure units with the cheapest attacker first to preserve big hitters.
                if (defender.CurrentHp == 1 && !defender.CanTriggerEndure)
                {
                    if (estDmg <= 20) bonus += 5;
                    else if (estDmg >= 50) bonus -= 2;
                }
                var highValue = AiPositionEvaluator.IsResourceProducer(defender) ||
                    AiPositionEvaluator.IsActivePowerSatelliteWithUpkeepAlly(state.PlayerBoard, defender) ||
                    AiPositionEvaluator.IsRangedThreat(defender) ||
                    (!defender.EffectsSuppressed &&
                     (defender.CardId == FlyingEyesRules.CardId ||
                      defender.CardId == FlyingEyeRules.CardId ||
                      defender.CardId == ScoutDroneRules.CardId)) ||
                    defender.Attack >= 15 ||
                    defender.CardId == OrcWarchiefRules.CardId ||
                    defender.CardId == OrcChieftainRules.CardId ||
                    defender.CardId == "RedDragon" ||
                    defender.CardId == "BlueDragon";
                if (highValue) return (attackerDies ? 104 : 108) + bonus;
                return (attackerDies ? 100 : 105) + bonus;
            }
            // Pop Endure or Phoenix's first life using the smallest lethal attacker (least overkill) first.
            if (!defender.IsInvincible && estDmg >= defender.CurrentHp && (defender.CanTriggerEndure || isUnrevivedPhoenix))
            {
                var overkill = estDmg - defender.CurrentHp;
                if (overkill < 15) bonus += 6;
                else if (overkill < 30) bonus += 3;
                else if (overkill >= 40) bonus -= 3;
            }
            if (attacker.CardId == FrostRules.CardId && !defender.IsFrozen)
                bonus += AiPositionEvaluator.IsTileUnderActiveHazard(state, PlayerId.Player, defender.Position) ? 7 : 4;
            return (attackerDies ? 92 : 98) + bonus;
        }

        private List<TileCoord> SelectStrategicPlacementTiles(BattleState state, CardDefinition definition, bool avoidHazardTiles)
        {
            var emptySafe = new List<TileCoord>(10);
            foreach (var coord in Coordinates)
            {
                if (state.AIBoard.GetOccupant(coord) != null) continue;
                if (avoidHazardTiles && AiMovementPolicy.IsAiTileHazard(state, coord)) continue;
                emptySafe.Add(coord);
            }
            if (!_useSmartPruning || emptySafe.Count <= 4)
                return emptySafe;

            var board = state.AIBoard;
            var masterFront = new TileCoord(state.AI.Master.Position.Column, 0);
            var isPowerSat = definition.CardId == PowerSatelliteRules.CardId;
            var isBlueDragon = definition.CardId == "BlueDragon";
            var isR320 = definition.CardId == R320Rules.CardId;
            var scienceUpkeep = definition is UnitCardDefinition uDef ? uDef.SciencePowerUpkeep
                : definition is BuildingCardDefinition bDef ? bDef.SciencePowerUpkeep : 0;
            var isRobot = definition is UnitCardDefinition robotUnit && robotUnit.HasRace(UnitRace.Robot);

            var selected = new List<TileCoord>(6);
            var addedGenericFront = false;
            var addedGenericRear = false;

            for (var i = 0; i < emptySafe.Count; i++)
            {
                var coord = emptySafe[i];
                var distinct = false;

                // 1. Tile directly guarding AI Master.
                if (coord.Equals(masterFront)) distinct = true;

                // 2. Front-row tile protecting an unprotected rear producer/ranged/wounded occupant.
                if (!distinct && coord.Row == 0)
                {
                    var rear = board.GetOccupant(new TileCoord(coord.Column, 1));
                    if (rear != null && rear.IsAlive &&
                        (AiPositionEvaluator.IsResourceProducer(rear) ||
                         AiPositionEvaluator.IsRangedThreat(rear) ||
                         PowerSatelliteRules.IsActiveSource(rear) ||
                         AiMovementPolicy.IsWounded(rear)))
                        distinct = true;
                }

                // 3. Back-row tile already guarded by a blocking front-row occupant.
                if (!distinct && coord.Row == 1)
                {
                    var front = board.GetOccupant(new TileCoord(coord.Column, 0));
                    if (front != null && front.IsAlive && !front.DoesNotBlockFrontRow)
                        distinct = true;
                }

                // 4. PowerSatellite <-> Science upkeep orthogonal adjacency synergy.
                if (!distinct && (isPowerSat || scienceUpkeep > 0))
                {
                    foreach (var occ in board.EnumerateOccupants())
                    {
                        if (occ == null || !occ.IsAlive || !PowerSatelliteRules.AreAdjacent(coord, occ.Position)) continue;
                        if (isPowerSat)
                        {
                            var occUpkeep = occ is UnitState ou ? ou.SciencePowerUpkeep : occ is BuildingState ob ? ob.SciencePowerUpkeep : 0;
                            if (occUpkeep > 0) { distinct = true; break; }
                        }
                        else if (PowerSatelliteRules.IsActiveSource(occ))
                        {
                            distinct = true; break;
                        }
                    }
                }

                // 5. R-320 <-> Robot same-column repair synergy.
                if (!distinct && (isR320 || isRobot))
                {
                    var partner = board.GetOccupant(R320Rules.GetOppositeRowCoord(coord));
                    if (partner != null && partner.IsAlive)
                    {
                        if (isR320 && R320Rules.IsEligibleRepairTarget(partner)) distinct = true;
                        else if (isRobot && R320Rules.IsR320(partner)) distinct = true;
                    }
                }

                // 6. BlueDragon enemy-facing column synergy (back row preferred).
                if (!distinct && isBlueDragon && coord.Row == 1)
                {
                    var facingCol = BoardState.ColumnCount - 1 - coord.Column;
                    if (state.PlayerBoard.GetOccupant(new TileCoord(facingCol, 0)) != null ||
                        state.PlayerBoard.GetOccupant(new TileCoord(facingCol, 1)) != null)
                        distinct = true;
                }

                if (distinct)
                {
                    selected.Add(coord);
                }
                else if (coord.Row == 0 && !addedGenericFront)
                {
                    addedGenericFront = true;
                    selected.Add(coord);
                }
                else if (coord.Row == 1 && !addedGenericRear)
                {
                    addedGenericRear = true;
                    selected.Add(coord);
                }
            }

            return selected.Count > 0 ? selected : emptySafe;
        }

        private static AiAction CreateSummonAction(
            CardDefinition definition,
            string handRuntimeId,
            TileCoord coord,
            int tempBonus,
            bool boostSpellAmpRear,
            int basePriority,
            bool hasDeployTarget,
            PlayerId deployTargetOwnerId,
            TileCoord deployTargetCoord)
        {
            if (definition is UnitCardDefinition)
            {
                return new AiAction(
                    basePriority + tempBonus,
                    new PlayUnitCardCommand(definition.CardId, coord, handRuntimeId, hasDeployTarget, deployTargetOwnerId, deployTargetCoord));
            }

            var bPrio = (boostSpellAmpRear && coord.Row == 1 ? Math.Max(basePriority, 94) : basePriority) + tempBonus;
            return new AiAction(
                bPrio,
                new PlayBuildingCardCommand(definition.CardId, coord, handRuntimeId, hasDeployTarget, deployTargetOwnerId, deployTargetCoord));
        }

        private static void AddDeployTargetedWeaponCasts(
            List<AiAction> group,
            BattleState state,
            WeaponSpellCardDefinition weapon,
            TileCoord masterCoord,
            string handRuntimeId,
            int tempBonus)
        {
            var allyTargets = new List<(TileCoord Coord, int Score)>();
            var enemyTargets = new List<(TileCoord Coord, int Score)>();
            foreach (var owner in new[] { PlayerId.AI, PlayerId.Player })
            {
                var board = state.GetBoard(owner);
                foreach (var coord in Coordinates)
                {
                    if (!DeployRules.IsLegalTarget(state, PlayerId.AI, weapon.CardId, owner, coord))
                    {
                        continue;
                    }

                    var target = board.GetOccupant(coord);
                    if (target == null) continue;
                    var score = target.Attack * 3 + target.MaxHp;
                    if (owner == PlayerId.AI) allyTargets.Add((coord, score));
                    else enemyTargets.Add((coord, score));
                }
            }

            if (allyTargets.Count > 0)
            {
                allyTargets.Sort((a, b) => b.Score.CompareTo(a.Score));
                for (var i = 0; i < Math.Min(3, allyTargets.Count); i++)
                {
                    group.Add(new AiAction(
                        90 + tempBonus - i,
                        new CastWeaponSpellCommand(
                            weapon.CardId,
                            PlayerId.AI,
                            masterCoord,
                            handRuntimeId,
                            hasDeployTarget: true,
                            deployTargetOwnerId: PlayerId.AI,
                            deployTargetCoord: allyTargets[i].Coord)));
                }
                return;
            }

            if (enemyTargets.Count > 0)
            {
                // Avoid helping strong enemy units; if forced to pick an enemy unit, pick the weakest one.
                enemyTargets.Sort((a, b) => a.Score.CompareTo(b.Score));
                group.Add(new AiAction(
                    74 + tempBonus,
                    new CastWeaponSpellCommand(
                        weapon.CardId,
                        PlayerId.AI,
                        masterCoord,
                        handRuntimeId,
                        hasDeployTarget: true,
                        deployTargetOwnerId: PlayerId.Player,
                        deployTargetCoord: enemyTargets[0].Coord)));
            }
        }

        private void AddDeployTargetedSummons(
            List<AiAction> group,
            BattleState state,
            CardDefinition definition,
            string handRuntimeId,
            List<TileCoord> candidateCoords,
            int tempBonus,
            bool boostSpellAmpRear)
        {
            var deployDamage = DeployRules.GetDamageAmount(definition.CardId);
            var isAssassinKillTrigger = definition.CardId == AssassinRules.CardId ||
                                        definition.CardId == MasterAssassinRules.CardId;
            var enemyTargets = new List<(PlayerId Owner, TileCoord Coord, int Priority, int TieScore)>();
            var allyTargets = new List<(PlayerId Owner, TileCoord Coord, int Priority, int TieScore)>();

            foreach (var owner in new[] { PlayerId.Player, PlayerId.AI })
            {
                var board = state.GetBoard(owner);
                foreach (var coord in Coordinates)
                {
                    if (!DeployRules.IsLegalTarget(state, PlayerId.AI, definition.CardId, owner, coord))
                        continue;
                    var target = board.GetOccupant(coord);
                    if (target == null) continue;

                    var defense = target.IsDrained ? 0 : target.PhysicalDefense;
                    var effectiveDamage = target.IsInvincible
                        ? 0
                        : Math.Max(0, (deployDamage - defense) * (target.IsDrained ? 3 : 1));
                    var killsTarget = effectiveDamage >= target.CurrentHp && effectiveDamage > 0;

                    if (owner == PlayerId.Player)
                    {
                        var prio = 72;
                        var tieScore = effectiveDamage * 10;
                        if (target.Kind == OccupantKind.Master)
                        {
                            prio = killsTarget ? 98 : 72;
                            tieScore += killsTarget ? 10000 : 100;
                        }
                        else if (killsTarget)
                        {
                            prio = isAssassinKillTrigger ? 92 : 86;
                            tieScore += 5000 + target.Attack * 20 + target.MaxHp * 5;
                        }
                        else
                        {
                            prio = 76;
                            tieScore += target.Attack * 10 + (effectiveDamage > 0 ? 200 : 0);
                        }
                        enemyTargets.Add((owner, coord, prio, tieScore));
                    }
                    else
                    {
                        var hasDestruction = OccupantDestructionService.HasActiveDestructionEffect(target);
                        if (_useSmartPruning && !hasDestruction)
                        {
                            allyTargets.Add((owner, coord, 55, 0));
                        }
                        else
                        {
                            var prio = hasDestruction && killsTarget ? 78 : 60;
                            allyTargets.Add((owner, coord, prio, hasDestruction ? 500 : 0));
                        }
                    }
                }
            }

            if (enemyTargets.Count == 0 && allyTargets.Count == 0)
            {
                for (var ci = 0; ci < candidateCoords.Count; ci++)
                {
                    group.Add(CreateSummonAction(definition, handRuntimeId, candidateCoords[ci], tempBonus, boostSpellAmpRear, 70, false, default, default));
                }
                return;
            }

            var selectedTargets = new List<(PlayerId Owner, TileCoord Coord, int Priority, int TieScore)>();
            selectedTargets.AddRange(enemyTargets);
            if (!_useSmartPruning || enemyTargets.Count == 0)
            {
                selectedTargets.AddRange(allyTargets);
            }
            else
            {
                for (var i = 0; i < allyTargets.Count; i++)
                {
                    if (allyTargets[i].TieScore > 0) selectedTargets.Add(allyTargets[i]);
                }
            }

            selectedTargets.Sort((a, b) =>
            {
                var c = b.Priority.CompareTo(a.Priority);
                if (c != 0) return c;
                c = b.TieScore.CompareTo(a.TieScore);
                if (c != 0) return c;
                c = a.Owner.CompareTo(b.Owner);
                if (c != 0) return c;
                c = a.Coord.Row.CompareTo(b.Coord.Row);
                if (c != 0) return c;
                return a.Coord.Column.CompareTo(b.Coord.Column);
            });

            var maxTargets = _useSmartPruning ? Math.Min(selectedTargets.Count, 4) : selectedTargets.Count;
            var maxCoordsForPrimary = candidateCoords.Count;
            var maxCoordsForSecondary = _useSmartPruning ? Math.Min(candidateCoords.Count, 2) : candidateCoords.Count;

            for (var ti = 0; ti < maxTargets; ti++)
            {
                var target = selectedTargets[ti];
                var coordLimit = ti == 0 ? maxCoordsForPrimary : maxCoordsForSecondary;
                for (var ci = 0; ci < coordLimit; ci++)
                {
                    group.Add(CreateSummonAction(
                        definition,
                        handRuntimeId,
                        candidateCoords[ci],
                        tempBonus,
                        boostSpellAmpRear,
                        target.Priority,
                        true,
                        target.Owner,
                        target.Coord));
                }
            }
        }

        private static int TacticalTargetGroup(BattleState state, IBattleCommand command)
        {
            if (command is AttackCommand attack)
            {
                var target = state.PlayerBoard.GetOccupant(attack.TargetCoord);
                if (target is MasterState) return 0;
                if (OccupantDestructionService.HasActiveDestructionEffect(target)) return 1;
            }
            else if (command is CastDamageSpellCommand spell)
            {
                var target = state.GetBoard(spell.TargetOwnerId).GetOccupant(spell.TargetCoord);
                if (spell.TargetOwnerId == PlayerId.Player && target is MasterState) return 2;
                if (OccupantDestructionService.HasActiveDestructionEffect(target)) return 3;
            }
            return -1;
        }

        private static void AddScript(List<AiAction> actions, BattleState state, ScriptedSpellCardDefinition card, string runtimeId, bool useSmartPruning, Dictionary<string, CardDefinition> cards, bool hasUnaffordableHandCard, bool isTemporaryReplicate)
        {
            if (card.EffectId == ManaShieldRules.EffectId)
            {
                var owners = useSmartPruning ? new[] { PlayerId.AI } : new[] { PlayerId.AI, PlayerId.Player };
                foreach (var owner in owners)
                    foreach (var coord in Coordinates)
                        if (ManaShieldRules.IsLegalTarget(state, PlayerId.AI, owner, coord))
                            actions.Add(new AiAction(90, new CastScriptedSpellCommand(card.CardId, owner, coord, runtimeId)));
            }
            else if (card.EffectId == PlasmaShieldRules.EffectId)
            {
                var owners = useSmartPruning ? new[] { PlayerId.AI } : new[] { PlayerId.AI, PlayerId.Player };
                foreach (var owner in owners)
                    foreach (var coord in Coordinates)
                        if (PlasmaShieldRules.IsLegalTarget(state, PlayerId.AI, owner, coord))
                            actions.Add(new AiAction(90, new CastScriptedSpellCommand(card.CardId, owner, coord, runtimeId)));
            }
            else if (card.EffectId == FireSpearRules.EffectId)
            {
                foreach (var owner in new[] { PlayerId.Player, PlayerId.AI })
                {
                    var columns = new HashSet<int>();
                    foreach (var coord in Coordinates)
                    {
                        if (columns.Contains(coord.Column) ||
                            !FireSpearRules.IsLegalTarget(state, PlayerId.AI, owner, coord)) continue;
                        if (useSmartPruning && owner == PlayerId.AI && !HasActiveDestructionInColumn(state.AIBoard, coord.Column))
                            continue;
                        columns.Add(coord.Column);
                        var prio = 90 + (useSmartPruning && owner == PlayerId.Player ? AreaColumnScore(state.PlayerBoard, coord.Column, 1) : 0);
                        actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, owner, coord, runtimeId)));
                    }
                }
            }
            else if (card.EffectId == "firewall")
            {
                foreach (var owner in new[] { PlayerId.Player, PlayerId.AI })
                    for (var row = 0; row < 2; row++)
                    {
                        if (useSmartPruning && owner == PlayerId.AI && !HasActiveDestructionInRow(state.AIBoard, row))
                            continue;
                        var prio = 85 + (useSmartPruning && owner == PlayerId.Player ? AreaRowScore(state.PlayerBoard, row) : 0);
                        actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, owner, new TileCoord(0, row), runtimeId)));
                    }
            }
            else if (card.EffectId == BiochemicalBombRules.EffectId)
            {
                foreach (var column in new[] { 0, 1 })
                {
                    var prio = 85 + (useSmartPruning ? AreaColumnScore(state.PlayerBoard, column, 4) : 0);
                    actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, PlayerId.Player, new TileCoord(column, 0), runtimeId)));
                }
            }
            else if (card.EffectId == CryoGrenadeRules.EffectId)
            {
                var enemyBoard = state.GetBoard(PlayerId.Player);
                for (var startColumn = 0; startColumn <= CryoGrenadeRules.MaxStartColumn; startColumn++)
                {
                    var hits = 0;
                    foreach (var occupant in enemyBoard.EnumerateOccupants())
                    {
                        if (occupant != null && occupant.IsAlive && !occupant.IsSealbound &&
                            CryoGrenadeRules.ContainsColumn(startColumn, occupant.Position.Column))
                        {
                            hits += occupant is MasterState ? 2 : (occupant.Attack >= 20 ? 2 : 1);
                            if (useSmartPruning && AiPositionEvaluator.IsTileUnderActiveHazard(state, PlayerId.Player, occupant.Position))
                                hits += 4;
                        }
                    }

                    if (hits > 0)
                        actions.Add(new AiAction(85 + (useSmartPruning ? Math.Min(10, hits) : 0),
                            new CastScriptedSpellCommand(card.CardId, PlayerId.Player, new TileCoord(startColumn, 0), runtimeId)));
                }
            }
            else if (card.EffectId == WhitePhosphorusGrenadeRules.EffectId)
            {
                for (var startColumn = 0; startColumn <= WhitePhosphorusGrenadeRules.MaxStartColumn; startColumn++)
                {
                    var prio = 85 + (useSmartPruning ? AreaColumnScore(state.PlayerBoard, startColumn, WhitePhosphorusGrenadeRules.AreaWidth) : 0);
                    actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, PlayerId.Player, new TileCoord(startColumn, 0), runtimeId)));
                }
            }
            else if (card.EffectId == GuRules.EffectId)
            {
                if (!useSmartPruning || GuRules.TryFindDestination(state, PlayerId.AI, out _))
                {
                    foreach (var coord in Coordinates)
                        if (useSmartPruning
                            ? GuRules.IsLegalTarget(state, PlayerId.AI, PlayerId.Player, coord)
                            : state.PlayerBoard.GetOccupant(coord) != null)
                        {
                        var enemy = state.PlayerBoard.GetOccupant(coord);
                        var prio = 90 + (useSmartPruning ? EnemyTargetPriorityBonus(state.PlayerBoard, enemy) : 0);
                        actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, PlayerId.Player, coord, runtimeId)));
                    }
                }
            }
            else if (card.EffectId == HuanShuRules.EffectId)
            {
                foreach (var coord in Coordinates)
                    if (useSmartPruning
                        ? HuanShuRules.IsLegalTarget(state, PlayerId.AI, PlayerId.Player, coord)
                        : state.PlayerBoard.GetOccupant(coord) != null)
                    {
                        var prio = 90 + (useSmartPruning ? EnemyTargetPriorityBonus(state.PlayerBoard, state.PlayerBoard.GetOccupant(coord)) : 0);
                        actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, PlayerId.Player, coord, runtimeId)));
                    }
            }
            else if (card.EffectId == "cheonra_jimang")
            {
                foreach (var coord in Coordinates)
                {
                    var enemy = state.PlayerBoard.GetOccupant(coord);
                    if (enemy == null) continue;
                    if (useSmartPruning && (!enemy.IsAlive || enemy.Kind != OccupantKind.Unit || enemy.IsSealbound || enemy.IsHiding))
                        continue;
                    var prio = 90 + (useSmartPruning ? EnemyTargetPriorityBonus(state.PlayerBoard, enemy) : 0);
                    actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, PlayerId.Player, coord, runtimeId)));
                }
            }
            else if (card.EffectId == AcupointSealRules.EffectId)
            {
                foreach (var coord in Coordinates)
                    if (AcupointSealRules.IsLegalTarget(state, PlayerId.AI, PlayerId.Player, coord))
                    {
                        var enemy = state.PlayerBoard.GetOccupant(coord);
                        var prio = 90 + (useSmartPruning ? EnemyTargetPriorityBonus(state.PlayerBoard, enemy) : 0);
                        if (useSmartPruning && enemy != null && AiPositionEvaluator.IsTileUnderActiveHazard(state, PlayerId.Player, coord))
                            prio += 3;
                        actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, PlayerId.Player, coord, runtimeId)));
                    }
            }
            else if (card.EffectId == FormlessPoisionRules.EffectId)
            {
                foreach (var coord in Coordinates)
                    if (FormlessPoisionRules.IsLegalTarget(state, PlayerId.AI, PlayerId.Player, coord))
                    {
                        var prio = 92 + (useSmartPruning ? EnemyTargetPriorityBonus(state.PlayerBoard, state.PlayerBoard.GetOccupant(coord)) : 0);
                        actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, PlayerId.Player, coord, runtimeId)));
                    }
            }
            else if (card.EffectId == DisarmRules.EffectId)
            {
                var enemyMaster = state.Player?.Master;
                if (enemyMaster != null && DisarmRules.IsLegalTarget(state, PlayerId.AI, PlayerId.Player, enemyMaster.Position))
                {
                    var weaponBonus = useSmartPruning
                        ? Math.Min(12, enemyMaster.EquippedWeaponAttackBonus / 4 + enemyMaster.EquippedWeaponDurability * 2)
                        : 0;
                    actions.Add(new AiAction(88 + weaponBonus, new CastScriptedSpellCommand(card.CardId, PlayerId.Player, enemyMaster.Position, runtimeId)));
                }
            }
            else if (card.EffectId == KillingStarRules.EffectId)
            {
                // Granting is ATK-neutral at cast time; prioritize high-HP / lifesteal / multi-hit Units.
                foreach (var coord in Coordinates)
                    if (KillingStarRules.IsLegalTarget(state, PlayerId.AI, PlayerId.AI, coord) &&
                        state.AIBoard.GetOccupant(coord).Kind == OccupantKind.Unit)
                    {
                        var prio = useSmartPruning ? 76 + AllyBuffPriorityBonus(state.AIBoard.GetOccupant(coord), card.EffectId) : 70;
                        actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, PlayerId.AI, coord, runtimeId)));
                    }
            }
            else if (card.EffectId == PrimordialQiRules.EffectId)
            {
                foreach (var coord in Coordinates)
                {
                    if (!PrimordialQiRules.IsLegalTarget(state, PlayerId.AI, PlayerId.AI, coord)) continue;
                    var ally = state.AIBoard.GetOccupant(coord);
                    if (useSmartPruning && ally.CurrentHp < 10) continue;
                    var prio = useSmartPruning ? 82 + AllyBuffPriorityBonus(ally, card.EffectId) : 74;
                    actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, PlayerId.AI, coord, runtimeId)));
                }
            }
            else if (card.EffectId == StalactiteMilkRules.EffectId)
            {
                foreach (var coord in Coordinates)
                {
                    if (!StalactiteMilkRules.IsLegalTarget(state, PlayerId.AI, PlayerId.AI, coord)) continue;
                    var ally = state.AIBoard.GetOccupant(coord);
                    var hasDebuff = ally.IsStunned || ally.IsFrozen || ally.IsUnderHuanShu ||
                                    ally.IsDrained || ally.IsErasure || ally.FalloutStacks > 0;
                    if (ally.CurrentHp < ally.MaxHp || hasDebuff)
                        actions.Add(new AiAction(75, new CastScriptedSpellCommand(card.CardId, PlayerId.AI, coord, runtimeId)));
                }
            }
            else if (card.EffectId == EmpRules.EffectId)
            {
                foreach (var coord in Coordinates)
                {
                    var enemy = state.PlayerBoard.GetOccupant(coord);
                    if (EmpRules.IsAffectedTarget(enemy) && !enemy.IsDrained)
                    {
                        actions.Add(new AiAction(85, new CastScriptedSpellCommand(card.CardId, runtimeId)));
                        break;
                    }
                }
            }
            else if (card.EffectId == BioEnhancerRules.EffectId)
            {
                foreach (var coord in Coordinates)
                    if (BioEnhancerRules.IsLegalTarget(state, PlayerId.AI, PlayerId.AI, coord))
                    {
                        var prio = 85 + (useSmartPruning ? AllyBuffPriorityBonus(state.AIBoard.GetOccupant(coord), card.EffectId) : 0);
                        actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, PlayerId.AI, coord, runtimeId)));
                    }
            }
            else if (card.EffectId == LifeInjectorRules.EffectId)
            {
                foreach (var coord in Coordinates)
                    if (LifeInjectorRules.IsLegalTarget(state, PlayerId.AI, PlayerId.AI, coord))
                    {
                        var prio = 85 + (useSmartPruning ? AllyBuffPriorityBonus(state.AIBoard.GetOccupant(coord), card.EffectId) : 0);
                        actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, PlayerId.AI, coord, runtimeId)));
                    }
            }
            else if (card.EffectId == NanoMachineRules.EffectId)
            {
                foreach (var coord in Coordinates)
                    if (NanoMachineRules.IsLegalTarget(state, PlayerId.AI, PlayerId.AI, coord))
                    {
                        var prio = 80 + (useSmartPruning ? AllyBuffPriorityBonus(state.AIBoard.GetOccupant(coord), card.EffectId) : 0);
                        actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, PlayerId.AI, coord, runtimeId)));
                    }
            }
            else if (card.EffectId == HPPotionRules.EffectId || card.EffectId == FastingPillRules.EffectId)
            {
                // Only heal own damaged Units or Master; healing an enemy is never proposed.
                foreach (var coord in Coordinates)
                {
                    if (!HPPotionRules.IsLegalTarget(state, PlayerId.AI, PlayerId.AI, coord)) continue;
                    var ally = state.AIBoard.GetOccupant(coord);
                    if (ally.CurrentHp < ally.MaxHp)
                        actions.Add(new AiAction(75, new CastScriptedSpellCommand(card.CardId, PlayerId.AI, coord, runtimeId)));
                }
            }
            else if (card.EffectId == StarAbsorbingTomeRules.EffectId)
            {
                // Life Steal only helps the AI's own Units/Master; the simulator scores the position.
                foreach (var coord in Coordinates)
                    if (StarAbsorbingTomeRules.IsLegalTarget(state, PlayerId.AI, PlayerId.AI, coord))
                    {
                        var prio = 70 + (useSmartPruning ? AllyBuffPriorityBonus(state.AIBoard.GetOccupant(coord), card.EffectId) : 0);
                        actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, PlayerId.AI, coord, runtimeId)));
                    }
            }
            else if (card.EffectId == JetpackRules.EffectId)
            {
                // Flying only helps the AI's own Units; the simulator scores the resulting position.
                foreach (var coord in Coordinates)
                    if (JetpackRules.IsLegalTarget(state, PlayerId.AI, PlayerId.AI, coord))
                    {
                        var prio = 70 + (useSmartPruning ? AllyBuffPriorityBonus(state.AIBoard.GetOccupant(coord), card.EffectId) : 0);
                        actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, PlayerId.AI, coord, runtimeId)));
                    }
            }
            else if (card.EffectId == ManaPotionRules.EffectId)
            {
                if (useSmartPruning && !HasMagicDamageOpportunity(state, card.Cost, cards)) return;
                actions.Add(new AiAction(useSmartPruning ? 96 : 80, new CastScriptedSpellCommand(card.CardId, runtimeId)));
            }
            else if (card.EffectId == FrostStormRules.EffectId ||
                     card.EffectId == SupereruptionRules.EffectId)
            {
                var summonCoords = FrostStormRules.FindSummonCoords(state, PlayerId.AI);
                if (summonCoords.Count == 0) return;
                var prio = summonCoords.Count >= 3 ? 92 : (summonCoords.Count == 2 ? 84 : 72);
                if (useSmartPruning && isTemporaryReplicate) prio += 4;
                actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, runtimeId)));
            }
            else if (card.EffectId == FlashbangRules.EffectId)
            {
                var hasHidden = false;
                var hasActiveEnemy = false;
                var hasHeavyCounter = false;
                foreach (var enemy in state.PlayerBoard.EnumerateOccupants())
                {
                    if (enemy == null || !enemy.IsAlive || enemy.IsSealbound) continue;
                    if (enemy.IsHiding) hasHidden = true;
                    if (!enemy.CannotAttack) hasActiveEnemy = true;
                    if (!enemy.CannotCounterattack && enemy.Attack >= 15) hasHeavyCounter = true;
                }
                if (useSmartPruning && !hasHidden && !hasActiveEnemy) return;
                var hasReadyAiAttacker = false;
                foreach (var ally in state.AIBoard.EnumerateOccupants())
                {
                    if (ally != null && ally.IsAlive && !ally.CannotAttack && !ally.HasSummoningSickness &&
                        ally.RemainingAttacksThisTurn > 0 && ally.Attack > 0)
                    {
                        hasReadyAiAttacker = true;
                        break;
                    }
                }
                var flashPrio = useSmartPruning && (hasHidden || (hasReadyAiAttacker && hasHeavyCounter)) ? 106 : 84;
                actions.Add(new AiAction(flashPrio, new CastScriptedSpellCommand(card.CardId, runtimeId)));
            }
            else if (card.EffectId == MayhemRules.EffectId)
            {
                if (!MayhemRules.CanCast(state)) return;
                if (useSmartPruning)
                {
                    var enemyUnits = 0;
                    var allyUnits = 0;
                    foreach (var occ in state.PlayerBoard.EnumerateOccupants())
                        if (occ != null && occ.IsAlive && occ.Kind == OccupantKind.Unit) enemyUnits++;
                    foreach (var occ in state.AIBoard.EnumerateOccupants())
                        if (occ != null && occ.IsAlive && occ.Kind == OccupantKind.Unit) allyUnits++;
                    // Avoid wasting 4 gold on an empty board where only Masters slap each other.
                    if (enemyUnits == 0 && allyUnits == 0) return;
                    var prio = enemyUnits > allyUnits ? 90 : 66;
                    actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, runtimeId)));
                }
                else
                {
                    actions.Add(new AiAction(78, new CastScriptedSpellCommand(card.CardId, runtimeId)));
                }
            }
            else if (card.EffectId == ClosedDoorTrainingRules.EffectId)
            {
                // Let AI Master get its free attack before self-sealing under Closed Door Training.
                var masterCanStillAttack = !state.AI.Master.CannotAttack && state.AI.Master.RemainingAttacksThisTurn > 0;
                var prio = useSmartPruning ? (masterCanStillAttack ? 64 : 88) : 80;
                actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, runtimeId)));
            }
            else if (card.EffectId == PowerBankRules.EffectId ||
                     card.EffectId == ManaStoneRules.EffectId ||
                     card.EffectId == ManaStoneBundleRules.EffectId ||
                     card.EffectId == RandomBoxRules.EffectId ||
                     card.EffectId == JarOfGreedRules.EffectId)
            {
                var isDraw = card.EffectId == JarOfGreedRules.EffectId || card.EffectId == RandomBoxRules.EffectId;
                var prio = useSmartPruning && (hasUnaffordableHandCard || (isDraw && state.AI.Hand.Count < state.AI.MaxHandSize))
                    ? 102
                    : 80;
                if (useSmartPruning && isTemporaryReplicate) prio += 4;
                actions.Add(new AiAction(prio, new CastScriptedSpellCommand(card.CardId, runtimeId)));
            }
            else
                actions.Add(new AiAction(80 + (useSmartPruning && isTemporaryReplicate ? 4 : 0), new CastScriptedSpellCommand(card.CardId, runtimeId)));
        }

        private static bool HasSciencePowerDemand(BattleState state, Dictionary<string, CardDefinition> cards)
        {
            var res = state.AI.Resources;
            var boardUpkeep = 0;
            foreach (var occ in state.AIBoard.EnumerateOccupants())
            {
                if (occ == null || !occ.IsAlive || occ.IsSealbound) continue;
                var upkeep = occ is UnitState u ? u.SciencePowerUpkeep : occ is BuildingState b ? b.SciencePowerUpkeep : 0;
                if (upkeep > 0 && !PowerSatelliteRules.IsUpkeepExempt(state.AIBoard, occ))
                    boardUpkeep += upkeep;
            }
            if (boardUpkeep > 0 && res.Power < boardUpkeep + 2) return true;

            var maxSciencePowerCost = 0;
            foreach (var hc in state.AI.Hand.Cards)
            {
                if (!cards.TryGetValue(hc.CardId, out var def) || def.Cost == null) continue;
                if (def.Cost.Power > maxSciencePowerCost) maxSciencePowerCost = def.Cost.Power;
            }
            return maxSciencePowerCost > 0 && res.Power < maxSciencePowerCost + boardUpkeep;
        }

        private static bool HasUnaffordableCardInHand(BattleState state, Dictionary<string, CardDefinition> cards)
        {
            foreach (var hc in state.AI.Hand.Cards)
            {
                if (!cards.TryGetValue(hc.CardId, out var def) || def.Cost == null) continue;
                if (!state.AI.Resources.CanAfford(def.Cost)) return true;
            }
            return false;
        }

        private bool HasMagicDamageOpportunity(BattleState state, ResourceSet extraCost) =>
            HasMagicDamageOpportunity(state, extraCost, _cards);

        private static bool HasMagicDamageOpportunity(BattleState state, ResourceSet extraCost, Dictionary<string, CardDefinition> cards)
        {
            foreach (var occ in state.AIBoard.EnumerateOccupants())
            {
                if (occ == null || !occ.IsAlive || occ.IsSealbound) continue;
                if (occ.CardId == "RedDragon" && !occ.EffectsSuppressed) return true;
                if (occ.DamageType == DamageType.Magic && !occ.HasSummoningSickness && !occ.CannotAttack &&
                    occ.RemainingAttacksThisTurn > 0 && occ.Attack > 0 && ManaCannonRules.CanPayAttackCost(state, occ))
                    return true;
            }
            foreach (var hand in state.AI.Hand.Cards)
            {
                if (!cards.TryGetValue(hand.CardId, out var def)) continue;
                var isMagicSpell = (def is DamageSpellCardDefinition dmg && dmg.DamageType == DamageType.Magic) ||
                    (def is ScriptedSpellCardDefinition scr && scr.Damage > 0 && scr.DamageType == DamageType.Magic);
                if (!isMagicSpell) continue;
                var combined = new ResourceSet(
                    extraCost.Mana + def.Cost.Mana,
                    extraCost.Qi + def.Cost.Qi,
                    extraCost.Power + def.Cost.Power,
                    extraCost.Gold + def.Cost.Gold);
                if (state.AI.Resources.CanAfford(combined)) return true;
            }
            return false;
        }

        private static int AllyBuffPriorityBonus(OccupantState ally, string effectId)
        {
            if (ally == null || !ally.IsAlive) return 0;
            var bonus = 0;
            var hits = Math.Max(1, ally.EffectiveHitsPerAttack);
            if (effectId == BioEnhancerRules.EffectId)
            {
                // ATK buffs multiply massively on multi-hitters (Cerberus 3x, A-212/A-413 2x) and high-impact carriers.
                if (hits >= 3) bonus += 7;
                else if (hits >= 2) bonus += 5;
                if (ally.CardId == "Hero" || ally.HasLifeSteal || ally.HasActiveFlying || ally.HasActivePiercing) bonus += 2;
                if (!ally.HasSummoningSickness && !ally.CannotAttack && ally.RemainingAttacksThisTurn > 0) bonus += 1;
                if (ally.Attack <= 0) bonus -= 4;
            }
            else if (effectId == LifeInjectorRules.EffectId || effectId == NanoMachineRules.EffectId)
            {
                if (ally.HasBerserker || ally.CardId == "Hero" || ally.CardId == OrcWarchiefRules.CardId ||
                    ally.CardId == "RedDragon" || ally.CardId == "BlueDragon" || ally.CardId == "GreenDragon")
                    bonus += 5;
                else if (AiPositionEvaluator.IsResourceProducer(ally) || hits >= 2 || ally.Attack >= 25)
                    bonus += 3;
            }
            else if (effectId == StarAbsorbingTomeRules.EffectId)
            {
                var power = ally.Attack * hits;
                if (power >= 45 || ally.CardId == "Hero") bonus += 6;
                else if (power >= 25) bonus += 3;
            }
            else if (effectId == JetpackRules.EffectId)
            {
                if (ally.AttackType == AttackType.Melee && ally.Attack * hits >= 25) bonus += 6;
                else if (ally.AttackType == AttackType.Melee && ally.Attack > 0) bonus += 3;
            }
            else if (effectId == KillingStarRules.EffectId)
            {
                if (ally.HasLifeSteal || HeroRules.IsHero(ally) || hits >= 2) bonus += 5;
                if (ally.CurrentHp >= 45) bonus += 4;
                else if (ally.CurrentHp >= 25) bonus += 2;
                else if (ally.CurrentHp <= 10) bonus -= 3;
            }
            else if (effectId == PrimordialQiRules.EffectId)
            {
                if (!ally.HasSummoningSickness && !ally.CannotAttack && ally.RemainingAttacksThisTurn > 0) bonus += 4;
                if (ally.IsHiding || ally.AttackType == AttackType.Ranged || ally.HasActiveFlying || ally.HasActivePiercing || hits >= 2) bonus += 3;
                if (ally.CurrentHp >= 40) bonus += 3;
                else if (ally.CurrentHp >= 20) bonus += 1;
            }
            return Math.Max(-4, Math.Min(8, bonus));
        }

        private static int EnemyTargetPriorityBonus(BoardState enemyBoard, OccupantState enemy)
        {
            if (enemy == null || !enemy.IsAlive) return 0;
            var bonus = 0;
            if (enemy.CardId == "RedDragon" || enemy.CardId == "BlueDragon" || enemy.CardId == "GreenDragon" ||
                enemy.CardId == "Hero" || enemy.CardId == "DemonKing" || enemy.CardId == OrcWarchiefRules.CardId)
                bonus += 6;
            else if (!enemy.EffectsSuppressed && enemy.CardId == FlyingEyesRules.CardId)
                bonus += 5;
            else if (enemy.CardId == OrcChieftainRules.CardId || enemy.CardId == GaebangChiefRules.CardId ||
                     enemy.CardId == MurimGrandStrategistRules.CardId || enemy.CardId == PhoenixRules.CardId ||
                     (!enemy.EffectsSuppressed &&
                      (enemy.CardId == FlyingEyeRules.CardId || enemy.CardId == ScoutDroneRules.CardId ||
                       enemy.CardId == InnRules.CardId)) ||
                     AiPositionEvaluator.IsResourceProducer(enemy) ||
                     AiPositionEvaluator.IsActivePowerSatelliteWithUpkeepAlly(enemyBoard, enemy))
                bonus += 4;
            else if (enemy.CardId == WerewolfRules.CardId)
            {
                var pack = 0;
                foreach (var o in enemyBoard.EnumerateOccupants())
                    if (o != null && o.IsAlive && o.CardId == WerewolfRules.CardId) pack++;
                bonus += pack >= 2 ? 3 : 1;
            }
            else if (enemy.Attack * Math.Max(1, enemy.EffectiveHitsPerAttack) >= 30)
                bonus += 3;
            else if (enemy.Attack >= 15)
                bonus += 1;
            return Math.Min(6, bonus);
        }

        private static int AreaColumnScore(BoardState enemyBoard, int startCol, int width)
        {
            var score = 0;
            for (var col = startCol; col < startCol + width && col < BoardState.ColumnCount; col++)
            {
                for (var row = 0; row < BoardState.RowCount; row++)
                {
                    var occ = enemyBoard.GetOccupant(new TileCoord(col, row));
                    if (occ == null || !occ.IsAlive || !occ.CanBeAffected) continue;
                    var isDrawEngine = !occ.EffectsSuppressed &&
                        (occ.CardId == FlyingEyesRules.CardId || occ.CardId == FlyingEyeRules.CardId ||
                         occ.CardId == ScoutDroneRules.CardId);
                    score += occ is MasterState ? 2 : (AiPositionEvaluator.IsResourceProducer(occ) || isDrawEngine || occ.Attack >= 20 ? 2 : 1);
                    if (!occ.CanMove || occ.CannotMoveDueToState) score += 2;
                }
            }
            return Math.Min(10, score);
        }

        private static int AreaRowScore(BoardState enemyBoard, int row)
        {
            var score = 0;
            for (var col = 0; col < BoardState.ColumnCount; col++)
            {
                var occ = enemyBoard.GetOccupant(new TileCoord(col, row));
                if (occ == null || !occ.IsAlive || !occ.CanBeAffected) continue;
                score += occ is MasterState ? 2 : 1;
                if (!occ.CanMove || occ.CannotMoveDueToState) score += 2;
            }
            return Math.Min(10, score);
        }

        private static bool HasActiveDestructionInColumn(BoardState board, int column)
        {
            for (var row = 0; row < BoardState.RowCount; row++)
            {
                var occ = board.GetOccupant(new TileCoord(column, row));
                if (OccupantDestructionService.HasActiveDestructionEffect(occ)) return true;
            }
            return false;
        }

        private static bool HasActiveDestructionInRow(BoardState board, int row)
        {
            for (var col = 0; col < BoardState.ColumnCount; col++)
            {
                var occ = board.GetOccupant(new TileCoord(col, row));
                if (OccupantDestructionService.HasActiveDestructionEffect(occ)) return true;
            }
            return false;
        }
    }
}
