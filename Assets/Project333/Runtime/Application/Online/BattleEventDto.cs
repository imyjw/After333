using System.Collections.Generic;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Cards;

namespace Project333.Runtime.Application.Online
{
    public enum BattleEventType
    {
        Unknown = 0,
        StateChanged = 1,
        TurnStarted = 2,
        TurnEnded = 3,
        CardPlayed = 4,
        SpellCast = 5,
        OccupantMoved = 6,
        AttackStarted = 7,
        DamageApplied = 8,
        HealingApplied = 9,
        OccupantRemoved = 10,
        BattleEnded = 11,
        ReconnectGraceStarted = 12,
        ReconnectGraceCancelled = 13,
        TurnTimerExpired = 14,
        // 15: retired (former RobotFusionResolved, card removed 2026-12-08). Do not reuse.
        // 16: retired (former OccupantAbsorbed, emitted only by Robot Fusion). Do not reuse.
        InvinciblePrevented = 17,
        HuanShuRedirected = 18,
        AreaSpellEffectTriggered = 19,
        CardDrawn = 20,
        TimedBombCountdown = 21,
        TrapInstalled = 22,
        TrapTriggered = 23,
        // A draw found the hand full; CardId is the discarded card, shown to both players (CC-20261218-05).
        CardDiscarded = 24
    }

    public sealed class BattleEventDto
    {
        public BattleEventType EventType { get; set; }

        public PlayerId SourceOwnerId { get; set; }

        public TileCoordDto SourceCoord { get; set; }

        public PlayerId TargetOwnerId { get; set; }

        public TileCoordDto TargetCoord { get; set; }

        public List<TileCoordDto> TargetCoords { get; set; } = new List<TileCoordDto>();

        public string RuntimeId { get; set; } = string.Empty;

        public string CardId { get; set; } = string.Empty;

        public string SourceRuntimeId { get; set; } = string.Empty;

        public string SourceCardId { get; set; } = string.Empty;

        public string EffectId { get; set; } = string.Empty;

        public int EffectIndex { get; set; }

        public int TrapCount { get; set; }

        public int RemainingTriggersBefore { get; set; }

        public int RemainingTriggersAfter { get; set; }

        public string TargetRuntimeId { get; set; } = string.Empty;

        public string TargetCardId { get; set; } = string.Empty;

        public int CardAttack { get; set; }

        public int CardMaxHp { get; set; }

        public int? CardSpellDamage { get; set; }

        public int AttackBonus { get; set; }

        public int HpBonus { get; set; }

        public int Amount { get; set; }

        public int HpBefore { get; set; }

        public int HpAfter { get; set; }

        // 치명타 damage packet (normal attack from Hiding). Missing in older payloads means false.
        public bool IsCritical { get; set; }

        // 불굴 triggered by this damage packet. Missing in older payloads means false.
        public bool IsEndureTriggered { get; set; }

        // Damage packet that hit but removed no HP (grey "0"). Missing in older payloads means false.
        public bool IsBlocked { get; set; }

        public bool IsDraw { get; set; }

        public AttackType AttackType { get; set; }

        public DamageType DamageType { get; set; }

        public BattleValueChangeCause ValueCause { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
