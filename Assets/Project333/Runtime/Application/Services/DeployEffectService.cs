using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Application.Services
{
    /// <summary>
    /// Resolves hand-summon Deploy (출정) effects after summon-cancel/silence traps (4-1)
    /// and before post-deploy summon traps such as SummonTrap (4-3).
    /// </summary>
    public static class DeployEffectService
    {
        public static void ValidateTargetBeforePlay(
            BattleState battleState,
            PlayerId casterId,
            string cardId,
            bool hasDeployTarget,
            PlayerId deployTargetOwnerId,
            TileCoord deployTargetCoord)
        {
            if (!DeployRules.RequiresTargetSelection(cardId))
            {
                return;
            }

            if (hasDeployTarget)
            {
                if (!DeployRules.IsLegalTarget(battleState, casterId, cardId, deployTargetOwnerId, deployTargetCoord))
                {
                    throw new InvalidOperationException("사용 가능한 대상이 아닙니다.");
                }

                return;
            }

            // Hearthstone-style rule: when at least one legal target exists, a target must be selected;
            // when no legal target exists on either board, summoning without a target is allowed.
            if (DeployRules.HasAnyLegalTarget(battleState, casterId, cardId))
            {
                throw new InvalidOperationException("출정 대상을 선택해야 합니다.");
            }
        }

        public static void Resolve(
            BattleState battleState,
            OccupantState summoned,
            bool hasDeployTarget,
            PlayerId deployTargetOwnerId,
            TileCoord deployTargetCoord)
        {
            if (battleState == null || battleState.IsEnded || summoned == null ||
                summoned.EffectsSuppressed || !DeployRules.HasDeploy(summoned.CardId))
            {
                return;
            }

            switch (DeployRules.GetEffectKind(summoned.CardId))
            {
                case DeployEffectKind.TargetedUnitOrMasterPhysicalDamage:
                    ResolveTargetedPhysicalDamage(
                        battleState,
                        summoned,
                        hasDeployTarget,
                        deployTargetOwnerId,
                        deployTargetCoord,
                        DeployRules.GetDamageAmount(summoned.CardId));
                    break;
                case DeployEffectKind.DestroyOpponentWeapon:
                    ResolveDestroyOpponentWeapon(battleState, summoned);
                    break;
                case DeployEffectKind.StealOpponentWeapon:
                    ResolveStealOpponentWeapon(battleState, summoned);
                    break;
            }
        }

        public static void ResolveWeaponDeploy(
            BattleState battleState,
            PlayerId casterId,
            string weaponCardId,
            bool hasDeployTarget,
            PlayerId deployTargetOwnerId,
            TileCoord deployTargetCoord)
        {
            if (battleState == null || battleState.IsEnded || !DeployRules.HasDeploy(weaponCardId))
            {
                return;
            }

            switch (DeployRules.GetEffectKind(weaponCardId))
            {
                case DeployEffectKind.TargetedUnitGrantRevive:
                    if (!hasDeployTarget)
                    {
                        return;
                    }

                    if (!DeployRules.IsLegalTarget(
                            battleState,
                            casterId,
                            weaponCardId,
                            deployTargetOwnerId,
                            deployTargetCoord))
                    {
                        return;
                    }

                    var target = battleState.GetBoard(deployTargetOwnerId)?.GetOccupant(deployTargetCoord);
                    target?.GrantRevive();
                    break;
            }
        }

        private static void ResolveTargetedPhysicalDamage(
            BattleState battleState,
            OccupantState summoned,
            bool hasDeployTarget,
            PlayerId deployTargetOwnerId,
            TileCoord deployTargetCoord,
            int damageAmount)
        {
            if (!hasDeployTarget || damageAmount <= 0)
            {
                return;
            }

            if (!DeployRules.IsLegalTarget(
                    battleState,
                    summoned.OwnerId,
                    summoned.CardId,
                    deployTargetOwnerId,
                    deployTargetCoord,
                    excludedRuntimeId: summoned.RuntimeId))
            {
                return;
            }

            var target = battleState.GetBoard(deployTargetOwnerId).GetOccupant(deployTargetCoord);
            if (target == null)
            {
                return;
            }

            var actualDamage = DamageResolutionRules.ApplyEffectDamage(target, damageAmount, DamageType.Physical);
            BattleValuePopupRecorder.RecordDamage(
                battleState,
                target,
                actualDamage,
                BattleValueChangeCause.Deploy,
                DamageType.Physical,
                summoned.OwnerId,
                summoned.RuntimeId,
                summoned.CardId);

            // Assassin / MasterAssassin kill passives also trigger when Deploy physical damage kills another Unit.
            var killedOtherUnit = !target.IsAlive &&
                                  target.Kind == OccupantKind.Unit &&
                                  !ReferenceEquals(target, summoned);
            var shouldReenterAssassinHiding = killedOtherUnit &&
                                              summoned.IsAlive &&
                                              !summoned.EffectsSuppressed &&
                                              (AssassinRules.IsAssassin(summoned) || MasterAssassinRules.IsMasterAssassin(summoned));
            if (killedOtherUnit && MasterAssassinRules.IsMasterAssassin(summoned) && !summoned.EffectsSuppressed)
            {
                var gained = new ResourceSet(0, 0, 0, MasterAssassinRules.KillGoldGain);
                battleState.GetPlayer(summoned.OwnerId).Resources.Add(gained);
                battleState.RecordResourceChange(new BattleResourceChangeEvent(
                    summoned.OwnerId,
                    MasterAssassinRules.CardId,
                    gained));
            }

            OccupantDestructionService.ResolveDefeatedOccupants(battleState);

            if (shouldReenterAssassinHiding && summoned.IsAlive && !summoned.EffectsSuppressed)
            {
                summoned.ReenterHiding();
            }
        }

        private static void ResolveDestroyOpponentWeapon(
            BattleState battleState,
            OccupantState summoned)
        {
            var opponentId = summoned.OwnerId == PlayerId.Player ? PlayerId.AI : PlayerId.Player;
            var opponentMaster = battleState.GetPlayer(opponentId)?.Master;
            if (opponentMaster == null || !opponentMaster.IsAlive || !opponentMaster.HasEquippedWeapon)
            {
                return;
            }

            var brokenWeapon = opponentMaster.BreakEquippedWeapon();
            if (brokenWeapon == null)
            {
                return;
            }

            battleState.RecordWeaponEvent(new BattleWeaponEvent(
                BattleWeaponEventKind.Broken,
                opponentId,
                brokenWeapon.CardId,
                opponentMaster.Position,
                brokenWeapon.AttackBonus,
                0,
                brokenWeapon.MaxDurability,
                brokenWeapon.AttackType,
                brokenWeapon.DamageType,
                wasReplaced: false));
        }

        private static void ResolveStealOpponentWeapon(
            BattleState battleState,
            OccupantState summoned)
        {
            var ownerId = summoned.OwnerId;
            var opponentId = ownerId == PlayerId.Player ? PlayerId.AI : PlayerId.Player;
            var ownMaster = battleState.GetPlayer(ownerId)?.Master;
            var opponentMaster = battleState.GetPlayer(opponentId)?.Master;
            if (ownMaster == null || !ownMaster.IsAlive || ownMaster.IsSealbound ||
                opponentMaster == null || !opponentMaster.IsAlive || !opponentMaster.HasEquippedWeapon)
            {
                return;
            }

            var stolenWeapon = opponentMaster.BreakEquippedWeapon();
            if (stolenWeapon == null)
            {
                return;
            }

            var replacedWeapon = ownMaster.EquipWeapon(stolenWeapon);

            // Stolen (not broken) on opponent Master: suppresses WeaponBreakVfx on opponent and triggers WeaponStealVfx.
            battleState.RecordWeaponEvent(new BattleWeaponEvent(
                BattleWeaponEventKind.Stolen,
                opponentId,
                stolenWeapon.CardId,
                opponentMaster.Position,
                stolenWeapon.AttackBonus,
                stolenWeapon.Durability,
                stolenWeapon.MaxDurability,
                stolenWeapon.AttackType,
                stolenWeapon.DamageType,
                wasReplaced: false));

            if (replacedWeapon != null)
            {
                battleState.RecordWeaponEvent(new BattleWeaponEvent(
                    BattleWeaponEventKind.Broken,
                    ownerId,
                    replacedWeapon.CardId,
                    ownMaster.Position,
                    replacedWeapon.AttackBonus,
                    0,
                    replacedWeapon.MaxDurability,
                    replacedWeapon.AttackType,
                    replacedWeapon.DamageType,
                    wasReplaced: true));
            }

            // Weapon's own Deploy effect (e.g. Necronomicon) intentionally does NOT re-trigger on steal.
            battleState.RecordWeaponEvent(new BattleWeaponEvent(
                BattleWeaponEventKind.Equipped,
                ownerId,
                stolenWeapon.CardId,
                ownMaster.Position,
                stolenWeapon.AttackBonus,
                stolenWeapon.Durability,
                stolenWeapon.MaxDurability,
                stolenWeapon.AttackType,
                stolenWeapon.DamageType,
                wasReplaced: replacedWeapon != null));
        }
    }
}
