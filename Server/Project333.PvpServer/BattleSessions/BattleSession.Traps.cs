using Project333.Runtime.Application.Online;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Effects;
using Project333.PvpServer.Messages;

namespace Project333.PvpServer.BattleSessions;

public sealed partial class BattleSession
{
    private void CompleteTrapAwareAttackPresentation(BattleEventDto attackEvent, List<BattleEventDto> events)
    {
        var resolution = _battleFlowController?.CurrentBattleState?.LastAttackResolution;
        if (resolution?.WasCancelledByTrap == true)
            events.Remove(attackEvent);
        else
            ApplyResolvedAttackTarget(attackEvent, events);

        if (resolution?.WasRedirectedByTrap == true)
        {
            // Place the triggered trap cue BEFORE AttackStarted so the client's animation grouping
            // keeps AttackStarted paired with all subsequent DamageApplied/OccupantRemoved packets.
            var trapEvents = new List<BattleEventDto>();
            AppendTrapEvents(trapEvents);
            var attackIndex = events.IndexOf(attackEvent);
            if (attackIndex >= 0) events.InsertRange(attackIndex, trapEvents);
            else events.AddRange(trapEvents);
            return;
        }

        // Publish the successful trigger before damage and missing-occupant feedback.
        var firstNew = events.Count;
        AppendTrapEvents(events);
        // 반탄강기·미러 필드 presentation needs the protected unit: name its tile in SourceCoord (unused for traps).
        if (resolution?.WasCancelledByTrap != true) return;
        for (var index = firstNew; index < events.Count; index++)
        {
            var trapEvent = events[index];
            if (trapEvent?.EventType == BattleEventType.TrapTriggered &&
                (string.Equals(trapEvent.SourceCardId, Project333.Runtime.Infrastructure.Data.ReboundingQiCardRules.CardId, StringComparison.Ordinal) ||
                 string.Equals(trapEvent.SourceCardId, Project333.Runtime.Infrastructure.Data.TrapMirrorFieldCardRules.CardId, StringComparison.Ordinal)))
                trapEvent.SourceCoord = ToServerTileCoord(resolution.ResolvedTargetCoord);
        }
    }

    private void CompleteTrapAwareSummonPresentation(List<BattleEventDto> events,
        ServerBattleSnapshot beforeSnapshot, PlayerIdDto actorId)
    {
        var state = _battleFlowController?.CurrentBattleState;
        if (state == null) return;
        // A newly summoned unit was not in the pre-command board; include its pre-hit
        // presentation snapshot so lethal trap damage has the ordinary removal cue.
        if (state.LastSummonedOccupant != null &&
            beforeSnapshot.FindByRuntimeId(state.LastSummonedOccupant.RuntimeId) == null)
            beforeSnapshot.Occupants.Add(CreatePresentationOccupantSnapshot(state.LastSummonedOccupant));
        AppendTrapEvents(events);
        AppendValuePopupEvents(events, actorId);
        AppendRemovedOccupantEvents(events, beforeSnapshot, CaptureBattleSnapshot(state));
        AppendBattleEndedEventIfNeeded(events);
    }

    private static bool WasSummonTrapTriggered(IReadOnlyList<BattleEventDto> events, string runtimeId) =>
        !string.IsNullOrWhiteSpace(runtimeId) && events.Any(candidate =>
            candidate?.EventType == BattleEventType.TrapTriggered &&
            string.Equals(candidate.SourceCardId, Project333.Runtime.Infrastructure.Data.SummonTrapCardRules.CardId, StringComparison.Ordinal) &&
            string.Equals(candidate.TargetRuntimeId, runtimeId, StringComparison.Ordinal));
    private void AppendTrapEvents(List<BattleEventDto> events)
    {
        var state = _battleFlowController?.CurrentBattleState;
        if (events == null || state == null) return;
        foreach (var trapEvent in state.TrapEvents)
        {
            if (trapEvent == null) continue;
            var dto = new BattleEventDto
            {
                EventType = trapEvent.Kind == BattleTrapEventKind.Installed
                    ? BattleEventType.TrapInstalled : BattleEventType.TrapTriggered,
                SourceOwnerId = ToDtoPlayerId(trapEvent.OwnerId),
                TrapCount = trapEvent.ArmedTrapCount
            };
            // Installation is generic globally, including the installer's ACK and combat log.
            if (trapEvent.Kind == BattleTrapEventKind.Triggered)
            {
                dto.CardId = dto.SourceCardId = trapEvent.CardId;
                dto.RuntimeId = dto.SourceRuntimeId = trapEvent.RuntimeId;
                dto.TargetOwnerId = ToDtoPlayerId(trapEvent.TargetOwnerId);
                dto.TargetRuntimeId = trapEvent.TargetRuntimeId;
                dto.TargetCardId = trapEvent.TargetCardId;
                if (string.Equals(trapEvent.CardId, Project333.Runtime.Infrastructure.Data.SummonTrapCardRules.CardId, StringComparison.Ordinal))
                    dto.CardSpellDamage = trapEvent.EffectAmount;
                dto.TargetCoord = trapEvent.TargetCoord.HasValue
                    ? ToServerTileCoord(trapEvent.TargetCoord.Value) : null;
            }
            events.Add(dto);
        }
        state.ClearTrapEvents();
    }

    private static bool WasReturnedByTrap(IReadOnlyList<BattleEventDto> events, string runtimeId)
    {
        return !string.IsNullOrWhiteSpace(runtimeId) && events.Any(candidate =>
            candidate?.EventType == BattleEventType.TrapTriggered &&
            string.Equals(candidate.SourceCardId, Project333.Runtime.Infrastructure.Data.TrapReturnCardRules.CardId, StringComparison.Ordinal) &&
            string.Equals(candidate.TargetRuntimeId, runtimeId, StringComparison.Ordinal));
    }

    private static bool WasReflectedByTrap(IReadOnlyList<BattleEventDto> events, string runtimeId)
    {
        return !string.IsNullOrWhiteSpace(runtimeId) && events.Any(candidate =>
            candidate?.EventType == BattleEventType.TrapTriggered &&
            (string.Equals(candidate.SourceCardId, Project333.Runtime.Infrastructure.Data.TrapMirrorFieldCardRules.CardId, StringComparison.Ordinal) ||
             string.Equals(candidate.SourceCardId, Project333.Runtime.Infrastructure.Data.ReboundingQiCardRules.CardId, StringComparison.Ordinal)) &&
            string.Equals(candidate.TargetRuntimeId, runtimeId, StringComparison.Ordinal));
    }

    private static bool WasDestructionTrapTriggered(IReadOnlyList<BattleEventDto> events)
    {
        return events.Any(candidate => candidate?.EventType == BattleEventType.TrapTriggered &&
            (string.Equals(candidate.SourceCardId,
                Project333.Runtime.Infrastructure.Data.ExplosiveReactiveArmourCardRules.CardId,
                StringComparison.Ordinal) ||
             string.Equals(candidate.SourceCardId,
                Project333.Runtime.Infrastructure.Data.IronDomeCardRules.CardId,
                StringComparison.Ordinal)));
    }

    private void AppendTrapCombatLogs(
        IReadOnlyList<BattleEventDto> events,
        ServerBattleSnapshot? beforeSnapshot)
    {
        var consumedTrapRuntimeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var trapEvent in events.Where(candidate =>
                     candidate?.EventType == BattleEventType.TrapInstalled ||
                     candidate?.EventType == BattleEventType.TrapTriggered))
        {
            bool triggered = trapEvent.EventType == BattleEventType.TrapTriggered;
            var sourceOwnerId = ToRuntimePlayerId(trapEvent.SourceOwnerId);
            var entry = new BattleCombatLogEntryDto
            {
                EntryType = triggered ? BattleCombatLogEntryType.TrapTriggered : BattleCombatLogEntryType.TrapInstalled,
                SourceOwnerId = sourceOwnerId,
                SourceCardId = triggered ? trapEvent.SourceCardId : string.Empty,
                Amount = trapEvent.TrapCount
            };
            if (triggered)
            {
                var targetOwnerId = ToRuntimePlayerId(trapEvent.TargetOwnerId);
                entry.TargetOwnerId = targetOwnerId;
                entry.TargetCardId = trapEvent.TargetCardId;
                if (trapEvent.TargetCoord != null) entry.TargetCoord = CloneTileCoord(trapEvent.TargetCoord)!;
                entry.SourcePreview = BattleCombatLogCardSnapshotDto.CreateSpellCard(
                    trapEvent.SourceCardId ?? string.Empty,
                    sourceOwnerId,
                    trapEvent.SourceRuntimeId ?? string.Empty);
                var targetPreview = CreateTrapTargetPreview(trapEvent, events, beforeSnapshot, targetOwnerId);
                if (targetPreview != null)
                {
                    entry.TargetPreview = targetPreview;
                    entry.TargetPreviews = new List<BattleCombatLogCardSnapshotDto> { targetPreview.Clone() };
                }
            }
            else
            {
                // Store canonical installed card for owner/replay; ProjectCombatLogForViewer hides it from opponent.
                var installedTrap = FindNewlyInstalledTrap(
                    _battleFlowController?.CurrentBattleState,
                    sourceOwnerId,
                    beforeSnapshot,
                    consumedTrapRuntimeIds);
                if (installedTrap != null)
                {
                    consumedTrapRuntimeIds.Add(installedTrap.RuntimeId);
                    entry.SourceCardId = installedTrap.CardId;
                    entry.SourcePreview = BattleCombatLogCardSnapshotDto.CreateSpellCard(
                        installedTrap.CardId,
                        sourceOwnerId,
                        installedTrap.RuntimeId);
                }
            }
            AppendCombatLogRecord(entry);
        }
    }

    private static ArmedTrapState? FindNewlyInstalledTrap(
        BattleState? state,
        PlayerId ownerId,
        ServerBattleSnapshot? beforeSnapshot,
        HashSet<string> consumedTrapRuntimeIds)
    {
        if (state == null)
        {
            return null;
        }

        foreach (var trap in state.ArmedTraps)
        {
            if (trap == null || trap.OwnerId != ownerId || string.IsNullOrWhiteSpace(trap.RuntimeId) ||
                consumedTrapRuntimeIds.Contains(trap.RuntimeId))
            {
                continue;
            }

            if (beforeSnapshot == null || !beforeSnapshot.ArmedTrapRuntimeIds.Contains(trap.RuntimeId))
            {
                return trap;
            }
        }

        return null;
    }

    private BattleCombatLogCardSnapshotDto? CreateTrapTargetPreview(
        BattleEventDto trapEvent,
        IReadOnlyList<BattleEventDto> events,
        ServerBattleSnapshot? beforeSnapshot,
        PlayerId targetOwnerId)
    {
        var targetRuntimeId = trapEvent.TargetRuntimeId ?? string.Empty;
        var target = beforeSnapshot?.FindByRuntimeId(targetRuntimeId) ??
                     (trapEvent.TargetCoord != null
                         ? beforeSnapshot?.FindByCoord(targetOwnerId, ToRuntimeCoord(trapEvent.TargetCoord))
                         : null);
        var preview = target?.Preview?.Clone();
        if (preview == null && !string.IsNullOrWhiteSpace(trapEvent.TargetCardId))
        {
            preview = CreateFallbackOccupantPreview(trapEvent.TargetCardId, targetOwnerId, targetRuntimeId);
        }
        if (preview == null) return null;
        preview.OwnerId = targetOwnerId;

        var trapDamageEvents = events
            .Where(candidate => candidate?.EventType == BattleEventType.DamageApplied &&
                                !string.IsNullOrWhiteSpace(targetRuntimeId) &&
                                string.Equals(candidate.TargetRuntimeId, targetRuntimeId, StringComparison.Ordinal) &&
                                (string.Equals(candidate.SourceCardId, trapEvent.SourceCardId, StringComparison.Ordinal) ||
                                 candidate.ValueCause == BattleValueChangeCause.Spell))
            .ToList();
        if (trapDamageEvents.Count > 0 && trapDamageEvents[0]!.HpBefore > 0)
        {
            preview.Hp = trapDamageEvents[0]!.HpBefore;
        }
        var state = _battleFlowController?.CurrentBattleState;
        if (string.Equals(trapEvent.SourceCardId, Project333.Runtime.Infrastructure.Data.SummonTrapCardRules.CardId, StringComparison.Ordinal) &&
            state?.LastSummonedOccupant != null &&
            string.Equals(state.LastSummonedOccupant.RuntimeId, targetRuntimeId, StringComparison.Ordinal) &&
            state.LastSummonedAttack > 0)
        {
            preview.Attack = state.LastSummonedAttack;
        }

        if (string.Equals(trapEvent.SourceCardId, Project333.Runtime.Infrastructure.Data.TrapReturnCardRules.CardId, StringComparison.Ordinal) ||
            string.Equals(trapEvent.SourceCardId, Project333.Runtime.Infrastructure.Data.IllusionArrayCardRules.CardId, StringComparison.Ordinal))
        {
            return preview.WithOutcome(0, false);
        }

        var remaining = state?.GetBoard(targetOwnerId)
            .EnumerateOccupants()
            .FirstOrDefault(candidate => string.Equals(candidate.RuntimeId, targetRuntimeId, StringComparison.Ordinal));
        var isRevivalPending = remaining?.IsDemonKingRevivalPending == true;

        if (string.Equals(trapEvent.SourceCardId, Project333.Runtime.Infrastructure.Data.ExplosiveReactiveArmourCardRules.CardId, StringComparison.Ordinal) ||
            string.Equals(trapEvent.SourceCardId, Project333.Runtime.Infrastructure.Data.IronDomeCardRules.CardId, StringComparison.Ordinal))
        {
            var destroyed = !isRevivalPending &&
                            (remaining == null || !remaining.IsAlive || IsRemoved(events, targetRuntimeId));
            return preview.WithOutcome(0, destroyed);
        }

        var damageTaken = trapDamageEvents.Sum(candidate => Math.Max(0, candidate!.Amount));
        var died = !isRevivalPending &&
                   (trapDamageEvents.Any(candidate => candidate!.HpAfter <= 0) || IsRemoved(events, targetRuntimeId));
        return preview.WithOutcome(damageTaken, died);
    }

    private static IReadOnlyList<BattleSessionArmedTrapSnapshot> CreateArmedTrapSnapshots(BattleState state)
    {
        return state.ArmedTraps.Where(trap => trap != null).Select(trap =>
            new BattleSessionArmedTrapSnapshot(
                trap.RuntimeId, trap.OwnerId.ToString(), trap.CardId,
                trap.TriggerType.ToString(), trap.EffectType.ToString(),
                CreateResourceSnapshot(trap.ActivationCost), trap.InstalledTurn,
                trap.UpgradeLevel, trap.IsTemporaryReplicate, trap.EffectAmount)).ToList();
    }

    private static void RestoreArmedTraps(BattleState state, IReadOnlyList<BattleSessionArmedTrapSnapshot>? traps)
    {
        state.ArmedTraps.Clear();
        state.Player.RestoreHiddenTrapCount(0);
        state.AI.RestoreHiddenTrapCount(0);
        foreach (var trap in traps ?? Array.Empty<BattleSessionArmedTrapSnapshot>())
        {
            state.ArmedTraps.Add(new ArmedTrapState(
                trap.RuntimeId, ParseRuntimePlayerId(trap.OwnerId, PlayerId.Player), trap.CardId,
                Enum.Parse<TrapTriggerType>(trap.TriggerType),
                Enum.Parse<TrapEffectType>(trap.EffectType),
                RestoreResourceSet(trap.ActivationCost), trap.InstalledTurn,
                trap.UpgradeLevel, trap.IsTemporaryReplicate, trap.EffectAmount));
        }
        // Reconnect/diagnostic restoration never replays installation or a prior trigger.
        state.ClearTrapEvents();
    }
}

public sealed record BattleSessionArmedTrapSnapshot(
    string RuntimeId, string OwnerId, string CardId,
    string TriggerType, string EffectType, BattleSessionResourceSnapshot ActivationCost,
    int InstalledTurn, int UpgradeLevel, bool IsTemporaryReplicate, int EffectAmount = 0);
