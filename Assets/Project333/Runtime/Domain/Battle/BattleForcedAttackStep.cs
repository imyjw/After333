using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Domain.Battle
{
    public sealed class BattleForcedAttackTargetOutcome
    {
        public BattleForcedAttackTargetOutcome(
            PlayerId ownerId,
            TileCoord coord,
            string runtimeId,
            string cardId,
            bool tookDamage,
            bool died)
        {
            OwnerId = ownerId;
            Coord = coord;
            RuntimeId = runtimeId ?? string.Empty;
            CardId = cardId ?? string.Empty;
            TookDamage = tookDamage;
            Died = died;
        }

        public PlayerId OwnerId { get; }
        public TileCoord Coord { get; }
        public string RuntimeId { get; }
        public string CardId { get; }
        public bool TookDamage { get; }
        public bool Died { get; }
    }

    /// <summary>
    /// Authoritative record of one sequential forced attack executed by a card such as Mayhem (아수라장).
    /// Drives exact sequential attack animations locally and structured online AttackStarted event batches on the server.
    /// </summary>
    public sealed class BattleForcedAttackStep
    {
        public BattleForcedAttackStep(
            string sourceEffectId,
            PlayerId attackerOwnerId,
            TileCoord attackerCoord,
            string attackerRuntimeId,
            string attackerCardId,
            string attackerEquippedWeaponCardId,
            AttackType attackerAttackType,
            DamageType attackerDamageType,
            PlayerId defenderOwnerId,
            TileCoord declaredTargetCoord,
            string declaredTargetRuntimeId,
            string declaredTargetCardId,
            TileCoord travelTargetCoord,
            string travelTargetRuntimeId,
            string travelTargetCardId,
            string travelTargetEquippedWeaponCardId,
            bool defenderCounterattacked,
            bool attackerTookDamage,
            bool attackerDied,
            IReadOnlyList<BattleValuePopupEvent> valuePopupEvents,
            IReadOnlyList<BattleForcedAttackTargetOutcome> defenderOutcomes)
        {
            SourceEffectId = sourceEffectId ?? string.Empty;
            AttackerOwnerId = attackerOwnerId;
            AttackerCoord = attackerCoord;
            AttackerRuntimeId = attackerRuntimeId ?? string.Empty;
            AttackerCardId = attackerCardId ?? string.Empty;
            AttackerEquippedWeaponCardId = attackerEquippedWeaponCardId ?? string.Empty;
            AttackerAttackType = attackerAttackType;
            AttackerDamageType = attackerDamageType;
            DefenderOwnerId = defenderOwnerId;
            DeclaredTargetCoord = declaredTargetCoord;
            DeclaredTargetRuntimeId = declaredTargetRuntimeId ?? string.Empty;
            DeclaredTargetCardId = declaredTargetCardId ?? string.Empty;
            TravelTargetCoord = travelTargetCoord;
            TravelTargetRuntimeId = travelTargetRuntimeId ?? string.Empty;
            TravelTargetCardId = travelTargetCardId ?? string.Empty;
            TravelTargetEquippedWeaponCardId = travelTargetEquippedWeaponCardId ?? string.Empty;
            DefenderCounterattacked = defenderCounterattacked;
            AttackerTookDamage = attackerTookDamage;
            AttackerDied = attackerDied;
            ValuePopupEvents = valuePopupEvents ?? Array.Empty<BattleValuePopupEvent>();
            DefenderOutcomes = defenderOutcomes ?? Array.Empty<BattleForcedAttackTargetOutcome>();
        }

        public string SourceEffectId { get; }
        public PlayerId AttackerOwnerId { get; }
        public TileCoord AttackerCoord { get; }
        public string AttackerRuntimeId { get; }
        public string AttackerCardId { get; }
        public string AttackerEquippedWeaponCardId { get; }
        public AttackType AttackerAttackType { get; }
        public DamageType AttackerDamageType { get; }
        public PlayerId DefenderOwnerId { get; }
        public TileCoord DeclaredTargetCoord { get; }
        public string DeclaredTargetRuntimeId { get; }
        public string DeclaredTargetCardId { get; }
        public TileCoord TravelTargetCoord { get; }
        public string TravelTargetRuntimeId { get; }
        public string TravelTargetCardId { get; }
        public string TravelTargetEquippedWeaponCardId { get; }
        public bool DefenderCounterattacked { get; }
        public bool AttackerTookDamage { get; }
        public bool AttackerDied { get; }
        public IReadOnlyList<BattleValuePopupEvent> ValuePopupEvents { get; }
        public IReadOnlyList<BattleForcedAttackTargetOutcome> DefenderOutcomes { get; }
    }
}
