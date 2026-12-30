using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Application.Services
{
    public sealed class AttackService
    {
        private readonly TargetingService _targetingService;
        private readonly Func<int, int> _randomIndexSelector;

        public AttackService()
            : this(new TargetingService(), null)
        {
        }

        public AttackService(TargetingService targetingService)
            : this(targetingService, null)
        {
        }

        public AttackService(
            TargetingService targetingService,
            Func<int, int> randomIndexSelector)
        {
            _targetingService = targetingService ?? throw new ArgumentNullException(nameof(targetingService));
            if (randomIndexSelector != null)
            {
                _randomIndexSelector = randomIndexSelector;
                return;
            }

            var random = new Random();
            _randomIndexSelector = random.Next;
        }

        public void Attack(BattleState battleState, PlayerId attackerOwnerId, TileCoord attackerCoord, TileCoord targetCoord)
        {
            if (battleState == null)
            {
                throw new ArgumentNullException(nameof(battleState));
            }

            if (battleState.Phase != PhaseType.Main)
            {
                throw new InvalidOperationException("자신의 행동 턴에만 행동할 수 있습니다.");
            }

            if (battleState.ActivePlayerId != attackerOwnerId)
            {
                throw new InvalidOperationException("자신의 턴에만 행동할 수 있습니다.");
            }

            var attackerBoard = battleState.GetBoard(attackerOwnerId);
            var declaredDefenderOwnerId = battleState.GetOpponent(attackerOwnerId).Id;
            var declaredDefenderBoard = battleState.GetBoard(declaredDefenderOwnerId);

            var attacker = attackerBoard.GetOccupant(attackerCoord);
            if (attacker == null)
            {
                throw new InvalidOperationException("공격자 타일이 비어있습니다.");
            }

            var declaredDefender = declaredDefenderBoard.GetOccupant(targetCoord);
            if (declaredDefender == null)
            {
                throw new InvalidOperationException("공격 대상 타일이 비어있습니다.");
            }

            ValidateAttacker(attacker, attackerOwnerId);

            var targetRejection = _targetingService.GetTargetRejectionMessage(battleState, attackerOwnerId, attackerCoord, targetCoord);
            if (!string.IsNullOrEmpty(targetRejection))
            {
                throw new InvalidOperationException(targetRejection);
            }

            // Reject an unaffordable action before any HuanShu random choice is made.
            if (!ManaCannonRules.CanPayAttackCost(battleState, attacker))
                throw new InvalidOperationException("자원이 부족합니다.");

            var resolvedTarget = ResolveAttackTarget(
                battleState,
                attacker,
                declaredDefenderOwnerId,
                targetCoord,
                declaredDefender);
            var defenderBoard = battleState.GetBoard(resolvedTarget.OwnerId);
            var defender = resolvedTarget.Occupant;
            var finalTargetOwnerId = resolvedTarget.OwnerId;
            var finalTargetCoord = resolvedTarget.Coord;
            // Pay once for the declared action only after every target validation succeeds.
            // ResourceSet preserves the common Mana-first, 1:1 Gold substitution rules.
            ManaCannonRules.PayAttackCost(battleState, attacker);
            TrapService.TryResolveAcceptedAttack(
                battleState,
                attacker,
                finalTargetOwnerId,
                finalTargetCoord,
                defender,
                _randomIndexSelector,
                out var trapResolution);
            if (trapResolution.WasRedirected && trapResolution.RedirectedTarget != null)
            {
                finalTargetOwnerId = trapResolution.RedirectedTargetOwnerId;
                finalTargetCoord = trapResolution.RedirectedTargetCoord;
                defender = trapResolution.RedirectedTarget;
                defenderBoard = battleState.GetBoard(finalTargetOwnerId);
            }

            battleState.RecordAttackResolution(new BattleAttackResolution(
                attackerOwnerId,
                attackerCoord,
                attacker.RuntimeId,
                attacker.CardId,
                declaredDefenderOwnerId,
                targetCoord,
                finalTargetOwnerId,
                finalTargetCoord,
                defender.RuntimeId,
                defender.CardId,
                resolvedTarget.WasHuanShuRedirected,
                trapResolution.WasCancelled,
                trapResolution.WasRedirected));

            if (trapResolution.WasCancelled)
            {
                // Direct trap destruction may already have reset a revived Demon King's
                // action count to zero. The accepted action still consumes one available use.
                attacker.RemainingAttacksThisTurn = Math.Max(0, attacker.RemainingAttacksThisTurn - 1);
                // Settle reflection deaths/revival and any aura loss after the canceled action.
                OccupantDestructionService.ResolveDefeatedOccupants(battleState);
                return;
            }

            // Capture Hiding once for this entire attack, then reveal before resolving combat.
            var isCritical = attacker.IsHiding;
            attacker.RevealHiding();
            var combatResult = ResolveCombat(
                battleState,
                defenderBoard,
                finalTargetCoord,
                attacker,
                defender,
                isCritical);

            var killedOtherUnitCount = CountDefeatedOtherUnits(attacker, combatResult.AffectedDefenders);
            var shouldReenterAssassinHiding = ShouldReenterKillHiding(attacker, killedOtherUnitCount);
            ResolveMasterAssassinKillGold(battleState, attacker, killedOtherUnitCount);

            var counterattacker = combatResult.Counterattacker;
            var counterKilledOtherUnitCount = CountCounterattackDefeatedOtherUnits(counterattacker, attacker);
            var shouldCounterattackerReenterHiding = ShouldReenterKillHiding(
                counterattacker,
                counterKilledOtherUnitCount);
            ResolveMasterAssassinKillGold(battleState, counterattacker, counterKilledOtherUnitCount);

            ResolveHeroAttackKillBonus(attacker, combatResult.AffectedDefenders);
            // 좀비 감염: before the shared resolver, so infected victims skip revival and 유산.
            ZombieInfectionService.ResolveAttackInfections(
                battleState, attacker, combatResult.AffectedDefenders, combatResult.Counterattacker);
            // 무기 내구도 (user decision 2026-12-21): consume 1 on executed attack and executed counterattack.
            // Trap-canceled attacks returned earlier and never lose durability.
            ConsumeEquippedWeaponDurability(battleState, attacker);
            if (combatResult.Counterattacker != null)
            {
                ConsumeEquippedWeaponDurability(battleState, combatResult.Counterattacker);
            }
            attacker.RemainingAttacksThisTurn -= 1;
            OccupantDestructionService.ResolveDefeatedOccupants(battleState);
            if (shouldReenterAssassinHiding && attacker.IsAlive && !attacker.EffectsSuppressed)
            {
                attacker.ReenterHiding();
            }

            if (shouldCounterattackerReenterHiding &&
                counterattacker != null &&
                counterattacker.IsAlive &&
                !counterattacker.EffectsSuppressed)
            {
                counterattacker.ReenterHiding();
            }

            // 스텔스 폭격기: attacking a building (actual target) hides it again after the attack settles.
            if (StealthBomberRules.ShouldReenterHidingAfterAttack(attacker, defender))
            {
                attacker.ReenterHiding();
            }
        }

        /// <summary>
        /// Executes a single forced normal attack for cards like Mayhem (아수라장):
        /// reuses full normal combat resolution (counterattack, defense, shielder, piercing, multi-hit,
        /// lifesteal, purify, hiding crit & reveal, kill passives, weapon durability, deaths/revivals/end)
        /// while skipping trap triggers, attack resource costs (ManaCannon), and RemainingAttacksThisTurn consumption.
        /// </summary>
        internal static BattleForcedAttackStep ExecuteForcedAttack(
            BattleState battleState,
            string sourceEffectId,
            OccupantState attacker,
            PlayerId defenderOwnerId,
            TileCoord targetCoord,
            Func<int, int> randomIndexSelector)
        {
            if (battleState == null || attacker == null)
            {
                return null;
            }

            var defenderBoard = battleState.GetBoard(defenderOwnerId);
            var defender = defenderBoard?.GetOccupant(targetCoord);
            if (defender == null || !defender.IsAlive)
            {
                return null;
            }

            var attackerOwnerId = attacker.OwnerId;
            var attackerCoord = attacker.Position;
            var attackerRuntimeId = attacker.RuntimeId;
            var attackerCardId = attacker.CardId;
            var attackerWeaponCardId = attacker.EquippedWeaponCardId;
            var attackerAttackType = attacker.AttackType;
            var attackerDamageType = attacker.DamageType;

            var declaredTargetRuntimeId = defender.RuntimeId;
            var declaredTargetCardId = defender.CardId;
            var shielderInfo = ShielderService.ResolveForNormalAttack(defenderBoard, targetCoord, attacker);
            var travelTarget = shielderInfo.IsProtected ? shielderInfo.Shielder : defender;
            var travelTargetCoord = travelTarget.Position;
            var travelTargetRuntimeId = travelTarget.RuntimeId;
            var travelTargetCardId = travelTarget.CardId;
            var travelTargetWeaponCardId = travelTarget.EquippedWeaponCardId;

            // Snapshot living occupants before this single forced attack to identify exact deaths from this step.
            var beforeOccupants = new Dictionary<string, (PlayerId OwnerId, TileCoord Coord, string CardId)>(StringComparer.Ordinal);
            foreach (var owner in new[] { PlayerId.Player, PlayerId.AI })
            {
                var board = battleState.GetBoard(owner);
                if (board == null) continue;
                foreach (var occ in board.EnumerateOccupants())
                {
                    if (occ != null && occ.IsAlive && !string.IsNullOrEmpty(occ.RuntimeId))
                    {
                        beforeOccupants[occ.RuntimeId] = (owner, occ.Position, occ.CardId);
                    }
                }
            }

            var popupStartIndex = battleState.ValuePopupEvents.Count;

            // Capture Hiding once for this entire forced attack, then reveal before resolving combat
            // so subsequent Mayhem attackers can immediately target this newly revealed unit.
            var isCritical = attacker.IsHiding;
            attacker.RevealHiding();

            var combatResult = ResolveCombat(
                battleState,
                defenderBoard,
                targetCoord,
                attacker,
                defender,
                isCritical);

            var killedOtherUnitCount = CountDefeatedOtherUnits(attacker, combatResult.AffectedDefenders);
            var shouldReenterAssassinHiding = ShouldReenterKillHiding(attacker, killedOtherUnitCount);
            ResolveMasterAssassinKillGold(battleState, attacker, killedOtherUnitCount);

            var counterattacker = combatResult.Counterattacker;
            var counterKilledOtherUnitCount = CountCounterattackDefeatedOtherUnits(counterattacker, attacker);
            var shouldCounterattackerReenterHiding = ShouldReenterKillHiding(
                counterattacker,
                counterKilledOtherUnitCount);
            ResolveMasterAssassinKillGold(battleState, counterattacker, counterKilledOtherUnitCount);

            ResolveHeroAttackKillBonus(attacker, combatResult.AffectedDefenders, randomIndexSelector);
            ZombieInfectionService.ResolveAttackInfections(
                battleState, attacker, combatResult.AffectedDefenders, combatResult.Counterattacker);

            ConsumeEquippedWeaponDurability(battleState, attacker);
            if (combatResult.Counterattacker != null)
            {
                ConsumeEquippedWeaponDurability(battleState, combatResult.Counterattacker);
            }

            OccupantDestructionService.ResolveDefeatedOccupants(battleState);

            if (shouldReenterAssassinHiding && attacker.IsAlive && !attacker.EffectsSuppressed)
            {
                attacker.ReenterHiding();
            }

            if (shouldCounterattackerReenterHiding &&
                counterattacker != null &&
                counterattacker.IsAlive &&
                !counterattacker.EffectsSuppressed)
            {
                counterattacker.ReenterHiding();
            }

            if (StealthBomberRules.ShouldReenterHidingAfterAttack(attacker, defender))
            {
                attacker.ReenterHiding();
            }

            // Extract exact popups and per-target outcomes produced by this forced attack step.
            var stepPopups = new List<BattleValuePopupEvent>();
            var attackerTookDamage = false;
            var attackerRevivalDeath = false;
            var defenderImpacts = new Dictionary<string, (PlayerId OwnerId, TileCoord Coord, string CardId, bool TookDamage, bool Died)>(StringComparer.Ordinal);

            for (var i = popupStartIndex; i < battleState.ValuePopupEvents.Count; i++)
            {
                var popup = battleState.ValuePopupEvents[i];
                if (popup == null) continue;
                stepPopups.Add(popup);

                if (!popup.IsHealing && !popup.IsBlocked && !popup.IsInvinciblePrevented)
                {
                    var isRevivalLethal = popup.HpBefore > 0 && popup.HpAfter <= 0;
                    if (string.Equals(popup.RuntimeId, attackerRuntimeId, StringComparison.Ordinal))
                    {
                        attackerTookDamage = true;
                        if (isRevivalLethal) attackerRevivalDeath = true;
                    }
                    else if (!string.IsNullOrEmpty(popup.RuntimeId))
                    {
                        if (defenderImpacts.TryGetValue(popup.RuntimeId, out var existing))
                        {
                            defenderImpacts[popup.RuntimeId] = (
                                existing.OwnerId, existing.Coord, existing.CardId,
                                true, existing.Died || isRevivalLethal);
                        }
                        else
                        {
                            var cardId = beforeOccupants.TryGetValue(popup.RuntimeId, out var info)
                                ? info.CardId : string.Empty;
                            defenderImpacts[popup.RuntimeId] = (
                                popup.OwnerId, popup.Coord, cardId,
                                true, isRevivalLethal);
                        }
                    }
                }
            }

            // Detect removals / deaths (occupant no longer at tile or dead Master).
            var attackerBoard = battleState.GetBoard(attackerOwnerId);
            var attackerAfter = attackerBoard?.GetOccupant(attackerCoord);
            var attackerDied = attackerRevivalDeath ||
                               attackerAfter == null ||
                               !ReferenceEquals(attackerAfter, attacker) ||
                               !attacker.IsAlive;

            foreach (var kv in beforeOccupants)
            {
                var rtId = kv.Key;
                if (string.Equals(rtId, attackerRuntimeId, StringComparison.Ordinal)) continue;
                var info = kv.Value;
                var occAfter = battleState.GetBoard(info.OwnerId)?.GetOccupant(info.Coord);
                var died = occAfter == null ||
                           !string.Equals(occAfter.RuntimeId, rtId, StringComparison.Ordinal) ||
                           !occAfter.IsAlive;
                if (!died) continue;

                if (defenderImpacts.TryGetValue(rtId, out var existing))
                {
                    defenderImpacts[rtId] = (existing.OwnerId, existing.Coord, existing.CardId, existing.TookDamage, true);
                }
                else
                {
                    defenderImpacts[rtId] = (info.OwnerId, info.Coord, info.CardId, false, true);
                }
            }

            var outcomes = new List<BattleForcedAttackTargetOutcome>(defenderImpacts.Count);
            foreach (var kv in defenderImpacts)
            {
                var v = kv.Value;
                outcomes.Add(new BattleForcedAttackTargetOutcome(v.OwnerId, v.Coord, kv.Key, v.CardId, v.TookDamage, v.Died));
            }

            return new BattleForcedAttackStep(
                sourceEffectId,
                attackerOwnerId,
                attackerCoord,
                attackerRuntimeId,
                attackerCardId,
                attackerWeaponCardId,
                attackerAttackType,
                attackerDamageType,
                defenderOwnerId,
                targetCoord,
                declaredTargetRuntimeId,
                declaredTargetCardId,
                travelTargetCoord,
                travelTargetRuntimeId,
                travelTargetCardId,
                travelTargetWeaponCardId,
                combatResult.Counterattacker != null,
                attackerTookDamage,
                attackerDied,
                stepPopups,
                outcomes);
        }

        private static void ConsumeEquippedWeaponDurability(BattleState battleState, OccupantState occupant)
        {
            if (occupant == null || !occupant.TryConsumeWeaponDurability(out var brokenWeapon) || brokenWeapon == null)
            {
                return;
            }

            battleState.RecordWeaponEvent(new BattleWeaponEvent(
                BattleWeaponEventKind.Broken,
                occupant.OwnerId,
                brokenWeapon.CardId,
                occupant.Position,
                brokenWeapon.AttackBonus,
                0,
                brokenWeapon.MaxDurability,
                brokenWeapon.AttackType,
                brokenWeapon.DamageType,
                wasReplaced: false));
        }

        private static int CountDefeatedOtherUnits(
            OccupantState attacker,
            IReadOnlyCollection<OccupantState> affectedDefenders)
        {
            var count = 0;
            foreach (var defeated in affectedDefenders)
            {
                if (!defeated.IsAlive &&
                    defeated.Kind == OccupantKind.Unit &&
                    defeated != attacker)
                {
                    count++;
                }
            }

            return count;
        }

        private static int CountCounterattackDefeatedOtherUnits(
            OccupantState counterattacker,
            OccupantState attacker)
        {
            return counterattacker != null &&
                   attacker != null &&
                   !attacker.IsAlive &&
                   attacker.Kind == OccupantKind.Unit &&
                   !ReferenceEquals(attacker, counterattacker)
                ? 1
                : 0;
        }

        private static bool ShouldReenterKillHiding(
            OccupantState attacker,
            int killedOtherUnitCount)
        {
            return (AssassinRules.IsAssassin(attacker) || MasterAssassinRules.IsMasterAssassin(attacker)) &&
                   attacker.IsAlive &&
                   !attacker.EffectsSuppressed &&
                   killedOtherUnitCount > 0;
        }

        private static void ResolveMasterAssassinKillGold(
            BattleState battleState,
            OccupantState attacker,
            int killedOtherUnitCount)
        {
            if (!MasterAssassinRules.IsMasterAssassin(attacker) ||
                attacker.EffectsSuppressed ||
                killedOtherUnitCount <= 0)
            {
                return;
            }

            var gained = new ResourceSet(0, 0, 0, checked(killedOtherUnitCount * MasterAssassinRules.KillGoldGain));
            battleState.GetPlayer(attacker.OwnerId).Resources.Add(gained);
            battleState.RecordResourceChange(new BattleResourceChangeEvent(
                attacker.OwnerId,
                MasterAssassinRules.CardId,
                gained));
        }

        private void ResolveHeroAttackKillBonus(OccupantState attacker, IReadOnlyCollection<OccupantState> affectedDefenders) =>
            ResolveHeroAttackKillBonus(attacker, affectedDefenders, _randomIndexSelector);

        private static void ResolveHeroAttackKillBonus(
            OccupantState attacker,
            IReadOnlyCollection<OccupantState> affectedDefenders,
            Func<int, int> randomIndexSelector)
        {
            if (!HeroRules.IsHero(attacker) || !attacker.IsAlive || attacker.EffectsSuppressed) return;
            // Resolve before destruction effects: only direct attack victims qualify, once per occupant.
            foreach (var defeated in affectedDefenders)
            {
                if (defeated.IsAlive || defeated.Kind == OccupantKind.Master || defeated.OwnerId == attacker.OwnerId) continue;
                var roll = randomIndexSelector(2);
                if (roll < 0 || roll > 1) throw new InvalidOperationException("Hero stat selector returned an invalid index.");
                if (roll == 0) attacker.ApplyCombatStatBuff(HeroRules.CardId, attackBonus: HeroRules.GrowthAmount);
                else attacker.ApplyCombatStatBuff(HeroRules.CardId, maxHpBonus: HeroRules.GrowthAmount);
            }
        }

        private ResolvedAttackTarget ResolveAttackTarget(
            BattleState battleState,
            OccupantState attacker,
            PlayerId declaredDefenderOwnerId,
            TileCoord declaredTargetCoord,
            OccupantState declaredDefender)
        {
            if (!attacker.IsUnderHuanShu)
            {
                return new ResolvedAttackTarget(
                    declaredDefenderOwnerId,
                    declaredTargetCoord,
                    declaredDefender,
                    wasHuanShuRedirected: false);
            }

            var candidates = new List<ResolvedAttackTarget>();
            AddHuanShuCandidates(
                battleState,
                PlayerId.Player,
                attacker,
                declaredDefenderOwnerId,
                declaredTargetCoord,
                candidates);
            AddHuanShuCandidates(
                battleState,
                PlayerId.AI,
                attacker,
                declaredDefenderOwnerId,
                declaredTargetCoord,
                candidates);

            if (candidates.Count == 0)
            {
                throw new InvalidOperationException("공격 가능한 대상이 없습니다.");
            }

            var selectedIndex = _randomIndexSelector(candidates.Count);
            if (selectedIndex < 0 || selectedIndex >= candidates.Count)
            {
                throw new InvalidOperationException("HuanShu random target selector returned an invalid index.");
            }

            return candidates[selectedIndex];
        }

        private static void AddHuanShuCandidates(
            BattleState battleState,
            PlayerId boardOwnerId,
            OccupantState attacker,
            PlayerId declaredDefenderOwnerId,
            TileCoord declaredTargetCoord,
            ICollection<ResolvedAttackTarget> candidates)
        {
            var board = battleState.GetBoard(boardOwnerId);
            foreach (var candidate in board.EnumerateOccupants())
            {
                if (!CanBeHuanShuRandomTarget(attacker, candidate))
                {
                    continue;
                }

                var wasRedirected = boardOwnerId != declaredDefenderOwnerId ||
                                    candidate.Position != declaredTargetCoord;
                candidates.Add(new ResolvedAttackTarget(
                    boardOwnerId,
                    candidate.Position,
                    candidate,
                    wasRedirected));
            }
        }

        private static bool CanBeHuanShuRandomTarget(
            OccupantState attacker,
            OccupantState candidate)
        {
            if (candidate == null ||
                ReferenceEquals(attacker, candidate) ||
                !candidate.IsAlive ||
                !candidate.CanBeAffected)
            {
                return false;
            }

            if (candidate.OwnerId != attacker.OwnerId && candidate.IsHiding)
            {
                return false;
            }

            return true;
        }

        private static void ValidateAttacker(OccupantState attacker, PlayerId attackerOwnerId)
        {
            if (attacker.OwnerId != attackerOwnerId)
            {
                throw new InvalidOperationException("상대 소환물로 공격할 수 없습니다.");
            }

            if (attacker.CannotAttack)
            {
                throw new InvalidOperationException("이 유닛을 공격 불가능한 상태입니다.");
            }

            if (attacker.HasSummoningSickness)
            {
                throw new InvalidOperationException("소환한 턴에는 공격할 수 없습니다.");
            }

            if (attacker.RemainingAttacksThisTurn <= 0)
            {
                throw new InvalidOperationException("이 유닛은 이미 공격했습니다.");
            }

            if (attacker.Attack <= 0)
            {
                throw new InvalidOperationException("공격력이 0이하인 유닛은 공격할 수 없습니다.");
            }

            if (attacker is BuildingState buildingState && !buildingState.CanAttackAsBuilding)
            {
                throw new InvalidOperationException("이 유닛은 공격할 수 없습니다.");
            }
        }

        private static CombatResolutionResult ResolveCombat(
            BattleState battleState,
            BoardState defenderBoard,
            TileCoord declaredTargetCoord,
            OccupantState attacker,
            OccupantState declaredDefender,
            bool isCritical)
        {
            var affectedDefenders = new HashSet<OccupantState>();
            var hitsPerAttack = attacker.EffectiveHitsPerAttack;
            var attackerDamagePerHit = DamageResolutionRules.GetDamageAgainst(attacker, declaredDefender);
            var attackerDamageType = attacker.DamageType;
            var initialShielderInfo = ShielderService.ResolveForNormalAttack(
                defenderBoard,
                declaredTargetCoord,
                attacker);
            var counterattacker = initialShielderInfo.IsProtected
                ? initialShielderInfo.Shielder
                : declaredDefender;
            // Purify (정화, user decision 2026-12-22): silence Undead target BEFORE damage & counterattack calculation.
            ApplyPurifyBeforeDamage(battleState, attacker, counterattacker);
            var defenderCounterDamage = DamageResolutionRules.GetDamageAgainst(counterattacker, attacker);
            var defenderCounterDamageType = counterattacker.DamageType;
            var defenderCounterHits = counterattacker.EffectiveHitsPerAttack;
            var defenderCanCounterattack =
                attacker.AttackType == AttackType.Melee &&
                counterattacker.AttackType == AttackType.Melee &&
                !counterattacker.CannotCounterattack &&
                defenderCounterDamage > 0;

            if (defenderCanCounterattack)
            {
                for (var hitIndex = 0; hitIndex < hitsPerAttack - 1; hitIndex++)
                {
                    ApplyAttackDamageToDeclaredTarget(
                        battleState,
                        defenderBoard,
                        declaredTargetCoord,
                        attacker,
                        attackerDamagePerHit,
                        attackerDamageType,
                        affectedDefenders,
                        isCritical);
                }

                ApplyFinalMeleeHitWithCounterattack(
                    battleState,
                    defenderBoard,
                    declaredTargetCoord,
                    attacker,
                    counterattacker,
                    attackerDamagePerHit,
                    attackerDamageType,
                    defenderCounterDamage,
                    defenderCounterDamageType,
                    defenderCounterHits,
                    affectedDefenders,
                    isCritical);
                return new CombatResolutionResult(affectedDefenders, counterattacker);
            }

            for (var hitIndex = 0; hitIndex < hitsPerAttack; hitIndex++)
            {
                ApplyAttackDamageToDeclaredTarget(
                    battleState,
                    defenderBoard,
                    declaredTargetCoord,
                    attacker,
                    attackerDamagePerHit,
                    attackerDamageType,
                    affectedDefenders,
                    isCritical);
            }

            return new CombatResolutionResult(affectedDefenders, null);
        }

        private static void ApplyAttackDamageToDeclaredTarget(
            BattleState battleState,
            BoardState defenderBoard,
            TileCoord declaredTargetCoord,
            OccupantState attacker,
            int attackerDamagePerHit,
            DamageType attackerDamageType,
            ISet<OccupantState> affectedDefenders,
            bool isCritical)
        {
            attackerDamagePerHit = SpellPowerRules.ApplyCurrent(
                battleState, attacker.OwnerId, attackerDamagePerHit, attackerDamageType);
            var shielderInfo = ShielderService.ResolveForNormalAttack(
                defenderBoard,
                declaredTargetCoord,
                attacker);
            if (shielderInfo.IsProtected)
            {
                affectedDefenders.Add(shielderInfo.Shielder);
                ApplyPurifyBeforeDamage(battleState, attacker, shielderInfo.Shielder);
                var shielderDamage = ResolveDeclaredTargetDamage(
                    attacker, shielderInfo.OriginalTarget, attackerDamagePerHit, attackerDamageType);
                var shielderHpBefore = Math.Max(0, shielderInfo.Shielder.CurrentHp);
                var resolvedShielderDamage = DamageResolutionRules.ResolveIncomingDamage(
                    shielderInfo.Shielder,
                    shielderDamage,
                    attackerDamageType, isCritical: isCritical);
                var absorbedDamage = DamageResolutionRules.ApplyAttackDamage(
                    shielderInfo.Shielder,
                    shielderDamage,
                    attackerDamageType, isCritical: isCritical);
                BattleValuePopupRecorder.RecordDamage(
                    battleState,
                    shielderInfo.Shielder,
                    absorbedDamage,
                    BattleValueChangeCause.NormalAttack,
                    attackerDamageType,
                    attacker.OwnerId,
                    attacker.RuntimeId,
                    attacker.CardId,
                    isCritical: isCritical);
                ApplyAttackHitEffects(battleState, attacker, ResolveAttackHit(attacker, shielderInfo.Shielder, absorbedDamage));
                var remainingDamage = Math.Max(0, resolvedShielderDamage - shielderHpBefore);
                if (remainingDamage > 0)
                {
                    affectedDefenders.Add(shielderInfo.OriginalTarget);
                    ApplyPurifyBeforeDamage(battleState, attacker, shielderInfo.OriginalTarget);
                    var overflowDamage = DamageResolutionRules.ApplyResolvedAttackDamage(
                        shielderInfo.OriginalTarget,
                        remainingDamage);
                    BattleValuePopupRecorder.RecordDamage(
                        battleState,
                        shielderInfo.OriginalTarget,
                        overflowDamage,
                        BattleValueChangeCause.NormalAttack,
                        attackerDamageType,
                        attacker.OwnerId,
                        attacker.RuntimeId,
                        attacker.CardId,
                        isCritical: isCritical);
                    ResolveGaebangBeggarMasterDamageGold(battleState, attacker, shielderInfo.OriginalTarget, overflowDamage);
                    ApplyAttackHitEffects(battleState, attacker, ResolveAttackHit(attacker, shielderInfo.OriginalTarget, overflowDamage));
                }

                var piercingDamage = ApplyPiercingDamageWithoutHitEffects(
                    battleState,
                    defenderBoard,
                    declaredTargetCoord,
                    attacker,
                    attackerDamagePerHit,
                    attackerDamageType,
                    affectedDefenders,
                    isCritical);
                ApplyAttackHitEffects(battleState, attacker, piercingDamage);

                return;
            }

            affectedDefenders.Add(shielderInfo.OriginalTarget);
            ApplyDirectAttackDamageAndEffects(
                battleState,
                shielderInfo.OriginalTarget,
                attacker,
                attackerDamagePerHit,
                attackerDamageType,
                isCritical);
            var directPiercingDamage = ApplyPiercingDamageWithoutHitEffects(
                battleState,
                defenderBoard,
                declaredTargetCoord,
                attacker,
                attackerDamagePerHit,
                attackerDamageType,
                affectedDefenders,
                isCritical);
            ApplyAttackHitEffects(battleState, attacker, directPiercingDamage);
        }

        private static void ApplyDirectAttackDamageAndEffects(
            BattleState battleState,
            OccupantState defender,
            OccupantState attacker,
            int attackerDamagePerHit,
            DamageType attackerDamageType,
            bool isCritical)
        {
            ApplyPurifyBeforeDamage(battleState, attacker, defender);
            var actualDamage = DamageResolutionRules.ApplyAttackDamage(
                defender,
                attackerDamagePerHit,
                attackerDamageType,
                DamageResolutionRules.ShouldHalveForFlying(attacker, defender), isCritical,
                DamageResolutionRules.GetTargetDamageMultiplier(attacker, defender));
            BattleValuePopupRecorder.RecordDamage(
                battleState,
                defender,
                actualDamage,
                BattleValueChangeCause.NormalAttack,
                attackerDamageType,
                attacker.OwnerId,
                attacker.RuntimeId,
                attacker.CardId,
                isCritical: isCritical);
            ResolveGaebangBeggarMasterDamageGold(battleState, attacker, defender, actualDamage);
            ApplyAttackHitEffects(battleState, attacker, ResolveAttackHit(attacker, defender, actualDamage));
        }

        private static void ApplyFinalMeleeHitWithCounterattack(
            BattleState battleState,
            BoardState defenderBoard,
            TileCoord declaredTargetCoord,
            OccupantState attacker,
            OccupantState counterattacker,
            int attackerDamagePerHit,
            DamageType attackerDamageType,
            int defenderCounterDamage,
            DamageType defenderCounterDamageType,
            int defenderCounterHits,
            ISet<OccupantState> affectedDefenders,
            bool isCritical)
        {
            // The final melee hit and counterattack are simultaneous: read both sides before HP changes.
            attackerDamagePerHit = SpellPowerRules.ApplyCurrent(
                battleState, attacker.OwnerId, attackerDamagePerHit, attackerDamageType);
            defenderCounterDamage = SpellPowerRules.ApplyCurrent(
                battleState, counterattacker.OwnerId, defenderCounterDamage, defenderCounterDamageType);
            var damageDealtByAttacker = ApplyAttackDamagePacketWithoutHitEffects(
                battleState,
                defenderBoard,
                declaredTargetCoord,
                attacker,
                attackerDamagePerHit,
                attackerDamageType,
                affectedDefenders,
                isCritical);
            damageDealtByAttacker += ApplyPiercingDamageWithoutHitEffects(
                battleState,
                defenderBoard,
                declaredTargetCoord,
                attacker,
                attackerDamagePerHit,
                attackerDamageType,
                affectedDefenders,
                isCritical);
            var counterattackDamage = 0;
            // Purify (정화, user decision 2026-12-22): also applies on melee counterattack before damage calculation.
            ApplyPurifyBeforeDamage(battleState, counterattacker, attacker);
            // The counterattacker's own hit count applies once per exchange, independently
            // of the attacker's hit count. Keep separate packets for defense and Endure.
            // As with the existing simultaneous exchange, defeat does not cancel these hits.
            for (var hitIndex = 0; hitIndex < defenderCounterHits; hitIndex++)
            {
                var hitDamage = DamageResolutionRules.ApplyAttackDamage(
                    attacker,
                    defenderCounterDamage,
                    defenderCounterDamageType,
                    DamageResolutionRules.ShouldHalveForFlying(counterattacker, attacker));
                counterattackDamage += ResolveAttackHit(counterattacker, attacker, hitDamage);
                BattleValuePopupRecorder.RecordDamage(
                    battleState,
                    attacker,
                    hitDamage,
                    BattleValueChangeCause.Counterattack,
                    defenderCounterDamageType,
                    counterattacker.OwnerId,
                    counterattacker.RuntimeId,
                    counterattacker.CardId);
                ResolveGaebangBeggarMasterDamageGold(battleState, counterattacker, attacker, hitDamage);
            }

            ApplyAttackHitEffectsIfAlive(battleState, attacker, damageDealtByAttacker);
            ApplyAttackHitEffectsIfAlive(battleState, counterattacker, counterattackDamage);
        }

        // User rule 2026-12-20: ranged Piercing hits the opposite row from either row, whereas
        // melee Piercing only pierces backward (front row -> rear row), never rear -> front.
        internal static bool CanPierceFromTargetRow(OccupantState attacker, int resolvedTargetRow)
        {
            if (attacker == null || !attacker.HasActivePiercing)
            {
                return false;
            }

            if (resolvedTargetRow == 0)
            {
                return true;
            }

            return resolvedTargetRow == 1 && attacker.AttackType == AttackType.Ranged;
        }

        private static int ApplyPiercingDamageWithoutHitEffects(
            BattleState battleState,
            BoardState defenderBoard,
            TileCoord resolvedTargetCoord,
            OccupantState attacker,
            int attackerDamagePerHit,
            DamageType attackerDamageType,
            ISet<OccupantState> affectedDefenders,
            bool isCritical)
        {
            if (attacker == null ||
                defenderBoard == null ||
                !CanPierceFromTargetRow(attacker, resolvedTargetCoord.Row))
            {
                return 0;
            }

            var oppositeRowCoord = new TileCoord(
                resolvedTargetCoord.Column,
                resolvedTargetCoord.Row == 0 ? 1 : 0);
            var oppositeRowOccupant = defenderBoard.GetOccupant(oppositeRowCoord);
            if (oppositeRowOccupant == null || !oppositeRowOccupant.IsAlive || oppositeRowOccupant.IsSealbound)
            {
                return 0;
            }

            // Reuse attack redirection without declaring another attack or triggering another counterattack.
            return ApplyAttackDamagePacketWithoutHitEffects(
                battleState,
                defenderBoard,
                oppositeRowCoord,
                attacker,
                attackerDamagePerHit,
                attackerDamageType,
                affectedDefenders,
                isCritical,
                BattleValueChangeCause.Piercing);
        }

        private static int ApplyAttackDamagePacketWithoutHitEffects(
            BattleState battleState,
            BoardState defenderBoard,
            TileCoord declaredTargetCoord,
            OccupantState attacker,
            int attackerDamagePerHit,
            DamageType attackerDamageType,
            ISet<OccupantState> affectedDefenders,
            bool isCritical,
            BattleValueChangeCause damageCause = BattleValueChangeCause.NormalAttack)
        {
            var shielderInfo = ShielderService.ResolveForNormalAttack(
                defenderBoard,
                declaredTargetCoord,
                attacker);
            if (!shielderInfo.IsProtected)
            {
                affectedDefenders.Add(shielderInfo.OriginalTarget);
                ApplyPurifyBeforeDamage(battleState, attacker, shielderInfo.OriginalTarget);
                var directDamage = DamageResolutionRules.ApplyAttackDamage(
                    shielderInfo.OriginalTarget,
                    attackerDamagePerHit,
                    attackerDamageType,
                    DamageResolutionRules.ShouldHalveForFlying(attacker, shielderInfo.OriginalTarget), isCritical,
                    DamageResolutionRules.GetTargetDamageMultiplier(attacker, shielderInfo.OriginalTarget));
                BattleValuePopupRecorder.RecordDamage(
                    battleState,
                    shielderInfo.OriginalTarget,
                    directDamage,
                    damageCause,
                    attackerDamageType,
                    attacker.OwnerId,
                    attacker.RuntimeId,
                    attacker.CardId,
                    isCritical: isCritical);
                ResolveGaebangBeggarMasterDamageGold(battleState, attacker, shielderInfo.OriginalTarget, directDamage);
                return ResolveAttackHit(attacker, shielderInfo.OriginalTarget, directDamage);
            }

            affectedDefenders.Add(shielderInfo.Shielder);
            ApplyPurifyBeforeDamage(battleState, attacker, shielderInfo.Shielder);
            var shielderDamage = ResolveDeclaredTargetDamage(
                attacker, shielderInfo.OriginalTarget, attackerDamagePerHit, attackerDamageType);
            var shielderHpBefore = Math.Max(0, shielderInfo.Shielder.CurrentHp);
            var resolvedShielderDamage = DamageResolutionRules.ResolveIncomingDamage(
                shielderInfo.Shielder,
                shielderDamage,
                attackerDamageType, isCritical: isCritical);
            var absorbedDamage = DamageResolutionRules.ApplyAttackDamage(
                shielderInfo.Shielder,
                shielderDamage,
                attackerDamageType, isCritical: isCritical);
            BattleValuePopupRecorder.RecordDamage(
                battleState,
                shielderInfo.Shielder,
                absorbedDamage,
                damageCause,
                attackerDamageType,
                attacker.OwnerId,
                attacker.RuntimeId,
                attacker.CardId,
                isCritical: isCritical);

            var totalDamage = ResolveAttackHit(attacker, shielderInfo.Shielder, absorbedDamage);
            var remainingDamage = Math.Max(0, resolvedShielderDamage - shielderHpBefore);
            if (remainingDamage <= 0)
            {
                return totalDamage;
            }

            affectedDefenders.Add(shielderInfo.OriginalTarget);
            ApplyPurifyBeforeDamage(battleState, attacker, shielderInfo.OriginalTarget);
            var overflowDamage = DamageResolutionRules.ApplyResolvedAttackDamage(
                shielderInfo.OriginalTarget,
                remainingDamage);
            BattleValuePopupRecorder.RecordDamage(
                battleState,
                shielderInfo.OriginalTarget,
                overflowDamage,
                damageCause,
                attackerDamageType,
                attacker.OwnerId,
                attacker.RuntimeId,
                attacker.CardId,
                isCritical: isCritical);
            ResolveGaebangBeggarMasterDamageGold(battleState, attacker, shielderInfo.OriginalTarget, overflowDamage);
            return totalDamage + ResolveAttackHit(attacker, shielderInfo.OriginalTarget, overflowDamage);
        }

        private static void ResolveGaebangBeggarMasterDamageGold(
            BattleState battleState,
            OccupantState damageSource,
            OccupantState damagedTarget,
            int actualDamage)
        {
            if (battleState == null ||
                damageSource == null ||
                damagedTarget == null ||
                actualDamage <= 0 ||
                !GaebangBeggarRules.IsGaebangBeggar(damageSource) ||
                damageSource.EffectsSuppressed ||
                damagedTarget.Kind != OccupantKind.Master ||
                damagedTarget.OwnerId == damageSource.OwnerId)
            {
                return;
            }

            var gained = new ResourceSet(0, 0, 0, GaebangBeggarRules.MasterDamageGoldGain);
            battleState.GetPlayer(damageSource.OwnerId).Resources.Add(gained);
            battleState.RecordResourceChange(new BattleResourceChangeEvent(
                damageSource.OwnerId,
                GaebangBeggarRules.CardId,
                gained));
        }

        private static int ResolveDeclaredTargetDamage(
            OccupantState attacker,
            OccupantState target,
            int rawDamage,
            DamageType damageType)
        {
            // Redirect the target's resolved packet; the Shielder's Flying flag never reduces it again.
            // A target-based multiplier (대공포 vs a flier) is part of that packet, so the Shielder absorbs it.
            return DamageResolutionRules.ResolveIncomingDamage(
                target, rawDamage, damageType, DamageResolutionRules.ShouldHalveForFlying(attacker, target),
                targetMultiplier: DamageResolutionRules.GetTargetDamageMultiplier(attacker, target));
        }

        private static void ApplyAttackHitEffectsIfAlive(BattleState battleState, OccupantState attacker, int actualDamageDealt)
        {
            if (attacker == null || attacker.CurrentHp <= 0)
            {
                return;
            }

            ApplyAttackHitEffects(battleState, attacker, actualDamageDealt);
        }

        // Single funnel for every attack/counter damage packet: applies on-hit statuses (프로스트 freeze)
        // and returns the 흡혈-eligible part of the damage.
        private static int ResolveAttackHit(OccupantState attacker, OccupantState damagedTarget, int actualDamage)
        {
            FrostRules.ApplyOnHitFreeze(attacker, damagedTarget, actualDamage);
            return LifeStealEligibleDamage(attacker, damagedTarget, actualDamage);
        }

        // User decisions 2026-11-30: 흡혈 heals for damage dealt to units and masters, including own-side
        // ones hit through 환술. Damage dealt to buildings never heals.
        private static int LifeStealEligibleDamage(OccupantState healer, OccupantState damagedTarget, int actualDamage) =>
            healer == null || damagedTarget == null || damagedTarget.Kind == OccupantKind.Building ? 0 : actualDamage;

        private static void ApplyPurifyBeforeDamage(BattleState battleState, OccupantState source, OccupantState target)
        {
            if (source == null || !source.HasActivePurify || !PurifyRules.IsPurifyTarget(target) || target.IsErasure)
            {
                return;
            }

            ErasureService.ApplyWithoutDestructionResolution(battleState, target);
        }

        // actualDamageDealt is the 흡혈-eligible damage (see LifeStealEligibleDamage).
        private static void ApplyAttackHitEffects(BattleState battleState, OccupantState attacker, int actualDamageDealt)
        {
            if (attacker == null || actualDamageDealt <= 0)
            {
                return;
            }

            if (attacker.HasActiveLifeSteal)
            {
                BattleValuePopupRecorder.HealAndRecord(
                    battleState,
                    attacker,
                    actualDamageDealt,
                    BattleValueChangeCause.LifeSteal,
                    attacker.OwnerId,
                    attacker.RuntimeId,
                    attacker.CardId);
            }
        }

        private readonly struct ResolvedAttackTarget
        {
            public ResolvedAttackTarget(
                PlayerId ownerId,
                TileCoord coord,
                OccupantState occupant,
                bool wasHuanShuRedirected)
            {
                OwnerId = ownerId;
                Coord = coord;
                Occupant = occupant;
                WasHuanShuRedirected = wasHuanShuRedirected;
            }

            public PlayerId OwnerId { get; }
            public TileCoord Coord { get; }
            public OccupantState Occupant { get; }
            public bool WasHuanShuRedirected { get; }
        }

        private sealed class CombatResolutionResult
        {
            public CombatResolutionResult(IReadOnlyCollection<OccupantState> affectedDefenders, OccupantState counterattacker)
            {
                AffectedDefenders = affectedDefenders;
                Counterattacker = counterattacker;
            }

            public IReadOnlyCollection<OccupantState> AffectedDefenders { get; }

            // The occupant that counterattacked in this exchange, or null when no counterattack happened.
            public OccupantState Counterattacker { get; }
        }
    }
}
