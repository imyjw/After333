using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;

namespace Project333.Runtime.Domain.Cards
{
    public enum DeployEffectKind
    {
        None = 0,
        TargetedUnitOrMasterPhysicalDamage = 1,
        TargetedUnitGrantRevive = 2,
        DestroyOpponentWeapon = 3,
        StealOpponentWeapon = 4,
    }

    public enum DeployTargetScope
    {
        None = 0,
        AnyUnitOrMaster = 1,
        AnyNonMasterUnitWithoutActiveRevive = 2,
    }

    /// <summary>
    /// Shared registration for hand-summon Deploy (출정) effects (2026-12-20).
    /// Mirrors LegacyRules: Card IDs already survive cloning, online projection, and persistence.
    /// Triggers only when summoned directly from hand (PlayUnitCard / PlayBuildingCard).
    /// </summary>
    public static class DeployRules
    {
        public const string TooltipTitleKo = "출정";
        public const string TooltipTitleEn = "Deploy";
        public const string TooltipDescriptionKo = "손패에서 소환할 때 효과가 발동한다.";
        public const string TooltipDescriptionEn = "Triggers its effect when summoned from your hand.";

        public static DeployEffectKind GetEffectKind(string cardId)
        {
            switch (cardId)
            {
                case AssassinRules.CardId:
                case MasterAssassinRules.CardId:
                    return DeployEffectKind.TargetedUnitOrMasterPhysicalDamage;
                case NecronomiconRules.CardId:
                    return DeployEffectKind.TargetedUnitGrantRevive;
                case AcidSlimeRules.CardId:
                    return DeployEffectKind.DestroyOpponentWeapon;
                case RelicCollectorRules.CardId:
                    return DeployEffectKind.StealOpponentWeapon;
                default:
                    return DeployEffectKind.None;
            }
        }

        public static bool HasDeploy(string cardId) => GetEffectKind(cardId) != DeployEffectKind.None;

        public static DeployTargetScope GetTargetScope(string cardId)
        {
            switch (GetEffectKind(cardId))
            {
                case DeployEffectKind.TargetedUnitOrMasterPhysicalDamage:
                    return DeployTargetScope.AnyUnitOrMaster;
                case DeployEffectKind.TargetedUnitGrantRevive:
                    return DeployTargetScope.AnyNonMasterUnitWithoutActiveRevive;
                default:
                    return DeployTargetScope.None;
            }
        }

        public static bool RequiresTargetSelection(string cardId) => GetTargetScope(cardId) != DeployTargetScope.None;

        public static int GetDamageAmount(string cardId)
        {
            switch (cardId)
            {
                case AssassinRules.CardId: return AssassinRules.DeployPhysicalDamage;
                case MasterAssassinRules.CardId: return MasterAssassinRules.DeployPhysicalDamage;
                default: return 0;
            }
        }

        public static bool IsLegalTarget(
            BattleState battleState,
            PlayerId casterId,
            string sourceCardId,
            PlayerId targetOwnerId,
            TileCoord targetCoord,
            string excludedRuntimeId = null)
        {
            if (battleState == null || !RequiresTargetSelection(sourceCardId))
            {
                return false;
            }

            var target = battleState.GetBoard(targetOwnerId)?.GetOccupant(targetCoord);
            return IsLegalTargetOccupant(sourceCardId, target, excludedRuntimeId, casterId);
        }

        public static bool IsLegalTargetOccupant(
            string sourceCardId,
            OccupantState target,
            string excludedRuntimeId = null,
            PlayerId? casterId = null)
        {
            if (target == null || !target.IsAlive)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(excludedRuntimeId) &&
                string.Equals(target.RuntimeId, excludedRuntimeId, StringComparison.Ordinal))
            {
                return false;
            }

            switch (GetTargetScope(sourceCardId))
            {
                case DeployTargetScope.AnyUnitOrMaster:
                    // User rule 2026-12-20: friendly/enemy units and Masters allowed; Buildings, Hiding, and Sealbound excluded.
                    return (target.Kind == OccupantKind.Unit || target.Kind == OccupantKind.Master) &&
                           !target.IsHiding &&
                           !target.IsSealbound;
                case DeployTargetScope.AnyNonMasterUnitWithoutActiveRevive:
                    // User rule 2026-12-23: friendly/enemy non-Master Units allowed; Buildings, Masters, Sealbound,
                    // enemy Hiding, and units with an unspent active Revive excluded; already-revived units can be re-granted.
                    if (target.Kind != OccupantKind.Unit || target.IsSealbound)
                    {
                        return false;
                    }
                    if (target.IsHiding && (!casterId.HasValue || target.OwnerId != casterId.Value))
                    {
                        return false;
                    }
                    return !(target.HasRevive && !target.ReviveUsed);
                default:
                    return false;
            }
        }

        public static bool HasAnyLegalTarget(
            BattleState battleState,
            PlayerId casterId,
            string sourceCardId,
            string excludedRuntimeId = null)
        {
            if (battleState == null || !RequiresTargetSelection(sourceCardId))
            {
                return false;
            }

            foreach (var owner in new[] { PlayerId.Player, PlayerId.AI })
            {
                var board = battleState.GetBoard(owner);
                if (board == null) continue;
                foreach (var occupant in board.EnumerateOccupants())
                {
                    if (IsLegalTargetOccupant(sourceCardId, occupant, excludedRuntimeId, casterId))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
