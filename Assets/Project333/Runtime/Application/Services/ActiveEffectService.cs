using System;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;

namespace Project333.Runtime.Application.Services
{
    // Like other scripted card effects, supported actives are registered by stable CardId.
    // Description text is never parsed as executable rules.
    public static class ActiveEffectService
    {
        public const string PowerPlantDescription = "1턴에 1번, 골드를 1 소모해서 전력을 2 얻는다.";
        public static bool HasActiveEffect(OccupantState occupant) =>
            occupant != null &&
            ((occupant.Kind == OccupantKind.Building &&
              string.Equals(occupant.CardId, PowerPlantRules.CardId, StringComparison.Ordinal)) ||
             R320Rules.IsR320(occupant) ||
             GigaFactoryRules.IsGigaFactory(occupant));

        public static bool RequiresTargetSelection(OccupantState occupant) =>
            GigaFactoryRules.IsGigaFactory(occupant);

        // Eligibility controls button visibility; affordability (and GigaFactory's board-robot precondition) is checked on activation.
        public static bool CanOfferActivation(BattleState state, PlayerId actor, TileCoord source)
        {
            if (state == null || state.IsEnded || state.Phase != PhaseType.Main ||
                state.ActivePlayerId != actor || state.PendingRobotFusion != null) return false;
            var occupant = state.GetBoard(actor).GetOccupant(source);
            if (!HasActiveEffect(occupant) || occupant.OwnerId != actor ||
                !occupant.IsAlive || occupant.CannotActivate ||
                occupant.LastActiveEffectTurnNumber == state.TurnNumber) return false;
            if (R320Rules.IsR320(occupant))
                return R320Rules.FindSameColumnRobotTarget(state, actor, source) != null;
            return true;
        }

        public static string GetCostFailureMessage(BattleState state, PlayerId actor, TileCoord source)
        {
            var occupant = state?.GetBoard(actor).GetOccupant(source);
            if (!HasActiveEffect(occupant)) return string.Empty;
            // 2026-12-06: R-320's repair has no resource cost, so it never fails on affordability.
            if (R320Rules.IsR320(occupant))
                return string.Empty;
            if (GigaFactoryRules.IsGigaFactory(occupant))
            {
                if (!state.GetPlayer(actor).Resources.CanAfford(GigaFactoryRules.ActiveCost))
                    return "자원이 부족합니다.";
                if (!GigaFactoryRules.HasEligibleCopyTarget(state, actor))
                    return GigaFactoryRules.MissingRobotFailureMessage;
                return string.Empty;
            }
            if (state.GetPlayer(actor).Resources.Gold < PowerPlantRules.TriggerGoldCost)
                return "자원이 부족합니다.";
            return string.Empty;
        }

        public static bool CanActivate(BattleState state, PlayerId actor, TileCoord source) =>
            CanOfferActivation(state, actor, source) && string.IsNullOrEmpty(GetCostFailureMessage(state, actor, source));

        public static void Activate(BattleState state, PlayerId actor, TileCoord source, string runtimeId) =>
            Activate(state, actor, source, runtimeId, hasTarget: false, targetCoord: default);

        public static void Activate(BattleState state, PlayerId actor, TileCoord source, string runtimeId, bool hasTarget, TileCoord targetCoord)
        {
            if (!CanOfferActivation(state, actor, source))
                throw new InvalidOperationException("지금은 액티브 효과를 사용할 수 없습니다.");
            var occupant = state.GetBoard(actor).GetOccupant(source);
            if (string.IsNullOrWhiteSpace(runtimeId) || occupant.RuntimeId != runtimeId)
                throw new InvalidOperationException("선택한 소환물이 변경되었습니다.");
            var costFailure = GetCostFailureMessage(state, actor, source);
            if (!string.IsNullOrEmpty(costFailure)) throw new InvalidOperationException(costFailure);
            var player = state.GetPlayer(actor);
            if (GigaFactoryRules.IsGigaFactory(occupant))
            {
                var board = state.GetBoard(actor);
                var copyTarget = hasTarget && board.IsInside(targetCoord)
                    ? board.GetOccupant(targetCoord)
                    : null;
                if (!GigaFactoryRules.IsEligibleCopyTarget(copyTarget))
                    throw new InvalidOperationException(GigaFactoryRules.InvalidTargetMessage);
                var beforeResources = player.Resources.Clone();
                player.Resources.Spend(GigaFactoryRules.ActiveCost);
                var actualSpent = new ResourceSet(
                    beforeResources.Mana - player.Resources.Mana,
                    beforeResources.Qi - player.Resources.Qi,
                    beforeResources.Power - player.Resources.Power,
                    beforeResources.Gold - player.Resources.Gold);
                occupant.RestoreActiveEffectUsage(state.TurnNumber);
                state.RecordResourceChange(new BattleResourceChangeEvent(actor, occupant.CardId, new ResourceSet(), actualSpent));
                var addedToHand = player.Hand.Count < player.MaxHandSize;
                if (addedToHand)
                {
                    player.Hand.Add(copyTarget.CardId);
                }
                state.RecordCardGeneration(new BattleCardGenerationEvent(
                    actor,
                    occupant.RuntimeId,
                    occupant.CardId,
                    source,
                    copyTarget.CardId,
                    addedToHand));
                return;
            }
            if (R320Rules.IsR320(occupant))
            {
                var target = R320Rules.FindSameColumnRobotTarget(state, actor, source);
                if (target == null)
                    throw new InvalidOperationException("같은 열에 수리할 기계 종족 유닛이 없습니다.");
                // Free active (2026-12-06): no resource spend and no resource-change event/log.
                occupant.RestoreActiveEffectUsage(state.TurnNumber);
                state.ClearAreaSpellEffectEvents();
                var popupIndexBefore = state.ValuePopupEvents.Count;
                BattleValuePopupRecorder.HealAndRecord(
                    state,
                    target,
                    R320Rules.RepairHealAmount,
                    BattleValueChangeCause.Spell,
                    actor,
                    occupant.RuntimeId,
                    occupant.CardId);
                state.RecordAreaSpellEffect(new BattleAreaSpellEffectEvent(
                    R320Rules.RepairEffectId,
                    occupant.CardId,
                    actor,
                    actor,
                    new[] { source, target.Position },
                    popupIndexBefore));
                return;
            }
            var spent = new ResourceSet(0, 0, 0, PowerPlantRules.TriggerGoldCost);
            var gained = new ResourceSet(0, 0, PowerPlantRules.PowerGain, 0);
            player.Resources.Spend(spent);
            player.Resources.Add(gained);
            occupant.RestoreActiveEffectUsage(state.TurnNumber);
            state.RecordResourceChange(new BattleResourceChangeEvent(actor, occupant.CardId, gained, spent));
        }
    }
}
